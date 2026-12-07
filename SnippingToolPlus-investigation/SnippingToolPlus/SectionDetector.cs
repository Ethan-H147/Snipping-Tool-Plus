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
                    area.Offset(monitor.Location);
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
        }
        finally { desktop.UnlockBits(data); }
        return regions;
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
            int start = 0, polarity = 0, continuousStart = 0, longestRun = 0, reversals = 0;
            for (int i = 0; i < span; i += SampleStep, pixel += along * SampleStep)
            {
                byte* previous = pixel - across;
                int b = pixel[0] - previous[0], g = pixel[1] - previous[1], r = pixel[2] - previous[2];
                int delta = Math.Abs(r) >= Math.Abs(g) ? r : g;
                if (Math.Abs(b) > Math.Abs(delta)) delta = b;
                int sign = delta >= 5 ? 1 : delta <= -5 ? -1 : 0;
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
                double coverage = (spansArea ? longestRun : end - start) / (double)span;
                // A heading or a control can meet the divider along its first row.
                // Accept that unbroken edge when it only changes polarity once or twice.
                if (coverage < .72 && !(spansArea && reversals <= 2)) continue;
                if (!spansArea && start > 12 && span - end > 12) continue;
                double score = coverage + (spansArea ? 1 : 0);
                // Among partial dividers a near-edge band often marks a title bar.
                if (horizontal && area.Width > area.Height && Math.Min(cut, extent - cut) < extent * .12)
                    score += .30;
                if (score <= best) continue;
                best = score;
                split = cut;
                horizontalSplit = horizontal;
            }
        }
    }
}
