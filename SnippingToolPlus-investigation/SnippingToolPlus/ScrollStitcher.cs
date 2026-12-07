using System.Drawing.Imaging;

namespace SnippingToolPlus;

// Match horizontal scanlines in the overlap. Repeated patterns with two equally
// plausible shifts cannot establish how far the document actually scrolled.
internal sealed class ScrollStitcher : IDisposable
{
    private readonly List<Bitmap> strips = [];
    private Bitmap lastFrame;
    private int lastStart;
    private uint[] previous;
    private uint[][]? previousBands;
    public int Height { get; private set; }
    public int Width { get; }
    public ScrollStitcher(Bitmap first)
    {
        Width = first.Width;
        Height = first.Height;
        previous = Fingerprint(first);
        lastFrame = (Bitmap)first.Clone();
    }

    internal static uint[] Fingerprint(Bitmap image) => FingerprintBands(image, 1)[0];

    private static unsafe uint[][] FingerprintBands(Bitmap image, int count)
    {
        var bands = Enumerable.Range(0, count).Select(_ => new uint[image.Height]).ToArray();
        int margin = Math.Min(18, image.Width / 10);
        var data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        try
        {
            for (int y = 0; y < image.Height; y++)
            {
                var pixels = (uint*)((byte*)data.Scan0 + y * data.Stride);
                for (int band = 0; band < count; band++)
                {
                    int left = margin + (image.Width - 2 * margin) * band / count;
                    int right = margin + (image.Width - 2 * margin) * (band + 1) / count;
                    uint hash = 2166136261;
                    for (int x = left; x < right; x += Math.Max(1, image.Width / count / 160))
                        hash = unchecked((hash ^ (pixels[x] & 0xffffff)) * 16777619);
                    bands[band][y] = hash;
                }
            }
        }
        finally { image.UnlockBits(data); }
        return bands;
    }

    // Zero means unchanged, -1 means there is insufficient evidence to join.
    internal static (int Shift, int OverlapTop, int OverlapEnd) MatchRows(uint[] before, uint[] after)
    {
        int height = before.Length;
        if (height != after.Length) return (-1, 0, 0);
        if (before.AsSpan().SequenceEqual(after)) return (0, 0, 0);
        // A page may pin its header and footer to the viewport. Match within
        // the moving content and keep the pinned edges only at the ends.
        int top = 0, end = height;
        while (top < end && before[top] == after[top]) top++;
        while (end > top && before[end - 1] == after[end - 1]) end--;
        int best = -1;
        double highest = 0, runnerUp = 0;
        int maxShift = Math.Min(height * 3 / 4, end - top - 9);
        for (int shift = 1; shift <= maxShift; shift++)
        {
            int equal = 0, matchingEdges = 0, edges = 0;
            int span = end - shift - top - 1;
            for (int y = top + 1; y < end - shift; y++)
            {
                bool edge = after[y] != after[y - 1] || before[y + shift] != before[y + shift - 1];
                if (edge) edges++;
                if (before[y + shift] != after[y]) continue;
                equal++;
                if (edge) matchingEdges++;
            }
            if (matchingEdges < 4) continue;
            double score = Math.Min((double)equal / span, (double)matchingEdges / edges);
            if (score > highest) { runnerUp = highest; highest = score; best = shift; }
            else runnerUp = Math.Max(runnerUp, score);
        }
        return highest >= .86 && highest - runnerUp >= .035 ? (best, top, end - best) : (-1, 0, 0);
    }

    // Chat panes can have a fixed composer, fading edges and a sidebar beside
    // moving text. Only rows unique in both frames can vote for a displacement.
    private static (int Shift, int OverlapTop, int OverlapEnd) MatchLandmarks(uint[][] before, uint[][] after, int lastStart)
    {
        int height = before[0].Length;
        var matches = new List<(int Band, int Y)>[height * 3 / 4 + 1];
        int changed = 0, stationary = 0, mostChanged = 0;
        for (int band = 0; band < before.Length; band++)
        {
            var oldRows = UniqueRows(before[band]);
            var newRows = UniqueRows(after[band]);
            int bandChanges = 0;
            for (int y = 0; y < height; y++)
                if (before[band][y] != after[band][y]) bandChanges++;
            changed += bandChanges;
            mostChanged = Math.Max(mostChanged, bandChanges);
            foreach (var (hash, y) in newRows)
            {
                if (y < 0 || !oldRows.TryGetValue(hash, out int oldY) || oldY < y) continue;
                int shift = oldY - y;
                if (shift == 0) { stationary++; continue; }
                if (shift >= matches.Length) continue;
                (matches[shift] ??= []).Add((band, y));
            }
        }
        var candidates = Enumerable.Range(1, matches.Length - 1)
            .Where(i => matches[i] != null).OrderByDescending(i => matches[i].Count).Take(2).ToArray();
        if (candidates.Length > 0)
        {
            int shift = candidates[0];
            var votes = matches[shift];
            int minSpan = Math.Clamp(height / 6, 24, 96);
            bool distinct = candidates.Length == 1 || votes.Count >= 2 * matches[candidates[1]].Count;
            if (distinct && votes.GroupBy(v => v.Band).Count(g => g.Count() >= 8 &&
                    g.Max(v => v.Y) - g.Min(v => v.Y) >= minSpan) >= 2)
            {
                var seamRows = votes.Where(v => v.Y + shift > lastStart).Select(v => v.Y).Order().ToArray();
                if (seamRows.Length > 0)
                {
                    int seam = seamRows[seamRows.Length / 2];
                    return (shift, seam, seam + 1);
                }
            }
        }
        // A caret or blinking control may keep repainting at the bottom. Require
        // substantial stationary detail and only a small localized difference.
        if (stationary >= 32 && changed <= height * before.Length / 100 && mostChanged <= height / 20 &&
            (candidates.Length == 0 || matches[candidates[0]].Count < 4))
            return (0, 0, 0);
        return (-1, 0, 0);
    }

    private static Dictionary<uint, int> UniqueRows(uint[] rows)
    {
        var indices = new Dictionary<uint, int>(rows.Length);
        for (int y = 0; y < rows.Length; y++)
            if (!indices.TryAdd(rows[y], y)) indices[rows[y]] = -1;
        return indices;
    }

    internal int Append(Bitmap frame)
    {
        if (frame.Width != Width || frame.Height != previous.Length) return -1;
        var rows = Fingerprint(frame);
        var (shift, overlapTop, overlapEnd) = MatchRows(previous, rows);
        uint[][]? bands = null;
        if (shift < 0)
        {
            previousBands ??= FingerprintBands(lastFrame, 6);
            bands = FingerprintBands(frame, 6);
            (shift, overlapTop, overlapEnd) = MatchLandmarks(previousBands, bands, lastStart);
        }
        if (shift <= 0) return shift;
        if (Height + shift > 32000 || (long)(Height + shift) * Width > 24000000)
            throw new InvalidOperationException("The capture reached its image size limit.");
        // Join within the shared moving rows, in coordinates of the new frame.
        // The first strip retains the original header, and Render takes the
        // footer from the last frame. Never cut behind rows already committed.
        overlapTop = Math.Max(overlapTop, lastStart - shift + 1);
        if (overlapTop >= overlapEnd) return -1;
        int nextStart = overlapTop + (overlapEnd - overlapTop) / 2;
        var nextFrame = (Bitmap)frame.Clone();
        try { strips.Add(lastFrame.Clone(new Rectangle(0, lastStart, Width, shift + nextStart - lastStart), PixelFormat.Format32bppRgb)); }
        catch { nextFrame.Dispose(); throw; }
        lastFrame.Dispose();
        lastFrame = nextFrame;
        lastStart = nextStart;
        Height += shift;
        previous = rows;
        previousBands = bands;
        return shift;
    }

    internal Bitmap Render()
    {
        var image = new Bitmap(Width, Height, PixelFormat.Format32bppRgb);
        try
        {
            using var g = Graphics.FromImage(image);
            int y = 0;
            foreach (var strip in strips) { g.DrawImageUnscaled(strip, 0, y); y += strip.Height; }
            var tail = new Rectangle(0, lastStart, Width, lastFrame.Height - lastStart);
            g.DrawImage(lastFrame, new Rectangle(0, y, Width, tail.Height), tail, GraphicsUnit.Pixel);
            return image;
        }
        catch { image.Dispose(); throw; }
    }
    public void Dispose() { lastFrame.Dispose(); foreach (var strip in strips) strip.Dispose(); }
}
