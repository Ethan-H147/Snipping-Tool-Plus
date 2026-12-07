using System.Drawing.Imaging;

namespace SnippingToolPlus;

internal static class SectionDetector
{
    // Sample along each possible divider, never across it: a one-pixel
    // border is often the only difference between adjacent dark UI panes.
    private const int SampleStep = 3;
    private const int MinimumThickness = 24;
    private const int MinimumSpan = 150;

    internal static unsafe List<Rectangle> Find(Bitmap desktop, Rectangle monitor)
    {
        var regions = new List<Rectangle>();
        if (monitor.Width <= 0 || monitor.Height <= 0) return regions;
        var data = desktop.LockBits(monitor, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            void Partition(Rectangle area, int depth)
            {
                double best = 0;
                int split = 0;
                bool horizontal = false;
                if (depth < 7)
                {
                    CheckLines(area, true, data, ref best, ref split, ref horizontal);
                    CheckLines(area, false, data, ref best, ref split, ref horizontal);
                }
                if (split == 0)
                {
                    regions.Add(area);
                    return;
                }
                var first = area;
                var second = area;
                if (horizontal) { first.Height = split; second.Y += split; second.Height -= split; }
                else { first.Width = split; second.X += split; second.Width -= split; }
                Partition(first, depth + 1);
                Partition(second, depth + 1);
            }
            Partition(new Rectangle(Point.Empty, monitor.Size), 0);
            // A shallow row below a toolbar may first need its own column
            // dividers resolved. Each refinement extends a vertical divider.
            while (RefineToolbars(regions, data)) { }
        }
        finally { desktop.UnlockBits(data); }
        for (int i = 0; i < regions.Count; i++)
        {
            var region = regions[i];
            region.Offset(monitor.Location);
            regions[i] = region;
        }
        return regions;
    }

    // A long header rule can stop at a sidebar, and the divider in a tab bar
    // can sit a few pixels to the side of the content divider beneath it.
    private static unsafe bool RefineToolbars(List<Rectangle> regions, BitmapData data)
    {
        bool changed = false;
        foreach (var bar in regions.ToArray())
        {
            if (bar.Width < 3 * bar.Height || !regions.Contains(bar)) continue;
            foreach (bool above in new[] { false, true })
            {
                // The first section below a toolbar can be a short row. Its sides
                // still identify where the sidebar and workspace columns meet.
                var neighbors = regions.Where(r => (above ? r.Bottom == bar.Top : r.Top == bar.Bottom) &&
                    r.Right > bar.Left && r.Left < bar.Right)
                    .OrderBy(r => r.Left).ToArray();
                int seam = above ? bar.Top : bar.Bottom;
                var continuous = neighbors.Where(r => !HasToolbarBoundary(data,
                    Math.Max(r.Left, bar.Left), Math.Min(r.Right, bar.Right), seam)).ToHashSet();
                var cuts = new List<int> { bar.Left };
                for (int i = 1; i < neighbors.Length; i++)
                {
                    int junction = neighbors[i].Left;
                    if (junction != neighbors[i - 1].Right) continue;
                    bool joinsBody = continuous.Contains(neighbors[i - 1]) || continuous.Contains(neighbors[i]);
                    int cut = FindToolbarDivider(data, bar, junction, above, joinsBody);
                    // A sidebar without a horizontal rule is one rectangular hit target.
                    // Use its body edge even if the short upper stroke drifts a few pixels.
                    if (cut != 0 && joinsBody) cut = junction;
                    if (cut - cuts[^1] >= MinimumThickness && bar.Right - cut >= MinimumThickness)
                        cuts.Add(cut);
                }
                if (cuts.Count == 1) continue;
                cuts.Add(bar.Right);
                changed = true;
                regions.Remove(bar);
                for (int i = 1; i < cuts.Count; i++)
                {
                    var piece = Rectangle.FromLTRB(cuts[i - 1], bar.Top, cuts[i], bar.Bottom);
                    var neighbor = Array.Find(neighbors, r => r.Left == piece.Left && r.Right == piece.Right);
                    if (continuous.Contains(neighbor))
                    {
                        regions.Remove(neighbor);
                        piece = Rectangle.Union(piece, neighbor);
                        // When a workspace toolbar ends at a navigation column,
                        // keep its short navigation row with the main list below.
                        if (!above && neighbor.Height < 2 * bar.Height)
                        {
                            var body = regions.Find(r => r.Top == piece.Bottom && r.Left == piece.Left &&
                                r.Right == piece.Right && r.Height >= 2 * piece.Height);
                            if (!body.IsEmpty)
                            {
                                regions.Remove(body);
                                piece = Rectangle.Union(piece, body);
                            }
                        }
                    }
                    regions.Add(piece);
                }
                break;
            }
        }
        return changed;
    }

    private static unsafe int FindToolbarDivider(BitmapData data, Rectangle bar, int junction, bool above, bool joinsBody)
    {
        int required = joinsBody ? Math.Max(12, bar.Height / 5) : (int)Math.Ceiling(bar.Height * .65);
        int best = 0, cut = 0;
        for (int x = Math.Max(bar.Left + MinimumThickness, junction - 8);
             x <= Math.Min(bar.Right - MinimumThickness, junction + 8); x++)
        {
            int run = 0;
            for (int i = 0; i < bar.Height; i++)
            {
                int y = above ? bar.Top + i : bar.Bottom - 1 - i;
                byte* p = (byte*)data.Scan0 + y * data.Stride + x * 4;
                if (HasEdge(p, p - 4)) run++;
                else if (i >= SampleStep || run > 0) break;
            }
            int score = run - Math.Abs(x - junction);
            // A rounded or interrupted rail can have a short visible stroke
            // beside Home. Require more evidence where two toolbars really meet.
            if (run < required || score <= best) continue;
            best = score;
            cut = x;
        }
        return cut;
    }

    private static unsafe bool HasToolbarBoundary(BitmapData data, int left, int right, int y)
    {
        int hits = 0;
        for (int x = left; x < right; x += SampleStep)
        {
            byte* p = (byte*)data.Scan0 + y * data.Stride + x * 4;
            if (HasEdge(p, p - data.Stride)) hits++;
        }
        return hits * SampleStep >= (right - left) * .15;
    }

    // An inset panel can cap two panes even when its rounded top edge does
    // not touch either side. Look for an internal divider ending at that edge.
    private static unsafe bool EndsDivider(byte* origin, int across, int along, int span, int cut, int extent)
    {
        int reach = Math.Min(96, Math.Min(cut, extent - cut - 1));
        if (reach < 24) return false;
        for (int i = MinimumThickness; i < span - MinimumThickness; i++)
        {
            byte* center = origin + cut * across + i * along;
            int upper = 0, lower = 0, samples = 0;
            int nearUpper = 0, nearLower = 0;
            for (int offset = 6; offset <= reach; offset += 6)
            {
                byte* a = center - offset * across;
                byte* b = center + offset * across;
                if (HasEdge(a, a - along)) upper++;
                if (HasEdge(b, b - along)) lower++;
                if (offset == 18) { nearUpper = upper; nearLower = lower; }
                samples++;
            }
            // A profile label can put strokes farther inside the panel. Give
            // the three samples immediately beyond the junction more weight.
            bool upperStops = upper <= samples * .2 || (nearUpper == 0 && upper <= samples * .5);
            bool lowerStops = lower <= samples * .2 || (nearLower == 0 && lower <= samples * .5);
            if ((upper >= samples * .9 && lowerStops) || (lower >= samples * .9 && upperStops))
                return true;
        }
        return false;
    }

    private static unsafe bool HasEdge(byte* p, byte* q) =>
        Math.Abs(p[0] - q[0]) >= 5 || Math.Abs(p[1] - q[1]) >= 5 || Math.Abs(p[2] - q[2]) >= 5;

    private static unsafe int EdgePolarity(byte* pixel, int across)
    {
        byte* previous = pixel - across;
        int b = pixel[0] - previous[0], g = pixel[1] - previous[1], r = pixel[2] - previous[2];
        int delta = Math.Abs(r) >= Math.Abs(g) ? r : g;
        if (Math.Abs(b) > Math.Abs(delta)) delta = b;
        return delta >= 5 ? 1 : delta <= -5 ? -1 : 0;
    }

    private static unsafe void CheckLines(Rectangle area, bool horizontal, BitmapData data,
        ref double best, ref int split, ref bool horizontalSplit)
    {
        int span = horizontal ? area.Width : area.Height;
        int extent = horizontal ? area.Height : area.Width;
        if (span < MinimumSpan || extent < MinimumThickness * 2) return;
        int across = horizontal ? data.Stride : 4;
        int along = horizontal ? 4 : data.Stride;
        byte* origin = (byte*)data.Scan0 + area.Top * data.Stride + area.Left * 4;
        for (int cut = MinimumThickness; cut <= extent - MinimumThickness; cut++)
        {
            byte* pixel = origin + cut * across;
            bool? endsDivider = null;
            int start = 0, polarity = 0, continuousStart = 0, longestRun = 0, reversals = 0;
            for (int i = 0; i < span; i += SampleStep, pixel += along * SampleStep)
            {
                int sign = EdgePolarity(pixel, across);
                // A one-pixel divider can erase a sample where it meets a wider
                // panel edge. Bridge that junction only if both sides continue
                // with the same contrast and a perpendicular stroke reaches it.
                if (sign == 0 && polarity != 0 && i + SampleStep < span &&
                    EdgePolarity(pixel + along * SampleStep, across) == polarity &&
                    (HasEdge(pixel - across, pixel - across - along) || HasEdge(pixel, pixel - along)))
                    sign = polarity;
                if (sign != polarity)
                {
                    if (polarity != 0 && sign != 0) reversals++;
                    polarity = sign;
                    start = i;
                }
                if (sign == 0)
                {
                    continuousStart = i + SampleStep;
                    longestRun = 0;
                    reversals = 0;
                    continue;
                }
                int end = Math.Min(span, i + SampleStep);
                longestRun = Math.Max(longestRun, end - start);
                // A divider may change from light-on-dark to dark-on-light where
                // another pane meets it. Its edge still continues across the junction.
                bool spansArea = continuousStart <= 2 * SampleStep && end >= span - 2 * SampleStep;
                int runStart = reversals <= 2 ? continuousStart : start;
                double coverage = (spansArea ? longestRun : end - runStart) / (double)span;
                // A heading or a control can meet the divider along its first row.
                // Accept that unbroken edge when it only changes polarity once or twice.
                if (coverage < .72 && !(spansArea && reversals <= 2)) continue;
                bool inset = runStart > 12 && span - end > 12;
                if (inset && (coverage < .90 || Math.Max(runStart, span - end) > Math.Min(32, span / 16))) continue;
                double score = coverage + (spansArea ? 1 : 0);
                // Among partial dividers a near-edge band often marks a title bar.
                if (horizontal && area.Width > area.Height && Math.Min(cut, extent - cut) < extent * .12)
                    score += .30;
                if (score <= best) continue;
                if (inset && !(endsDivider ??= EndsDivider(origin, across, along, span, cut, extent))) continue;
                best = score;
                split = cut;
                horizontalSplit = horizontal;
            }
        }
    }
}
