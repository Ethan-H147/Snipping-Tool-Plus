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
    public int Height { get; private set; }
    public int Width { get; }
    public ScrollStitcher(Bitmap first)
    {
        Width = first.Width;
        Height = first.Height;
        previous = Fingerprint(first);
        lastFrame = (Bitmap)first.Clone();
    }

    internal static unsafe uint[] Fingerprint(Bitmap image)
    {
        var rows = new uint[image.Height];
        var data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        try
        {
            for (int y = 0; y < image.Height; y++)
            {
                var pixels = (uint*)((byte*)data.Scan0 + y * data.Stride);
                uint hash = 2166136261;
                // Ignore the outer edges where scrollbars and focus rings live.
                int margin = Math.Min(18, image.Width / 10);
                for (int x = margin; x < image.Width - margin; x += Math.Max(1, image.Width / 160))
                    hash = unchecked((hash ^ (pixels[x] & 0xffffff)) * 16777619);
                rows[y] = hash;
            }
        }
        finally { image.UnlockBits(data); }
        return rows;
    }

    // Zero means unchanged, -1 means there is insufficient evidence to join.
    internal static int Displacement(uint[] before, uint[] after)
    {
        int height = before.Length;
        if (height != after.Length) return -1;
        if (before.AsSpan().SequenceEqual(after)) return 0;
        // A page may pin its header and footer to the viewport. Match within
        // the moving content and keep the pinned edges only at the ends.
        int top = 0, bottom = 0;
        while (top < height / 4 && before[top] == after[top]) top++;
        while (bottom < height / 4 && before[height - bottom - 1] == after[height - bottom - 1]) bottom++;
        int best = -1;
        double highest = 0, runnerUp = 0;
        for (int shift = 1; shift <= height * 3 / 4; shift++)
        {
            int count = height - shift, equal = 0, matchingEdges = 0, edges = 0;
            int span = count - top - bottom - 1;
            if (span < 8) continue;
            for (int y = top + 1; y < count - bottom; y++)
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
        return highest >= .86 && highest - runnerUp >= .035 ? best : -1;
    }

    internal int Append(Bitmap frame)
    {
        if (frame.Width != Width || frame.Height != previous.Length) return -1;
        var rows = Fingerprint(frame);
        int shift = Displacement(previous, rows);
        if (shift <= 0) return shift;
        if (Height + shift > 32000 || (long)(Height + shift) * Width > 24000000)
            throw new InvalidOperationException("The capture reached its image size limit.");
        // Join near the middle of the overlap so fixed headers and footers
        // don't get copied into every strip of the long screenshot.
        int nextStart = (frame.Height - shift) / 2;
        var nextFrame = (Bitmap)frame.Clone();
        try { strips.Add(lastFrame.Clone(new Rectangle(0, lastStart, Width, shift + nextStart - lastStart), PixelFormat.Format32bppRgb)); }
        catch { nextFrame.Dispose(); throw; }
        lastFrame.Dispose();
        lastFrame = nextFrame;
        lastStart = nextStart;
        Height += shift;
        previous = rows;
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
