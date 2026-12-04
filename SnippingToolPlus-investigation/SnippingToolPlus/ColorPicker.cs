using System.Numerics;
using System.Text.RegularExpressions;
using System.Globalization;

namespace SnippingToolPlus;

internal enum ColorFormat { HEX, RGB, HSL }

internal static class ColorPicker
{
    internal static string Value(Color pixel, ColorFormat format) => format switch
    {
        ColorFormat.HEX => $"#{pixel.R:X2}{pixel.G:X2}{pixel.B:X2}",
        ColorFormat.RGB => $"rgb({pixel.R}, {pixel.G}, {pixel.B})",
        _ => string.Create(CultureInfo.InvariantCulture,
            $"hsl({Math.Round(pixel.GetHue()) % 360}, {pixel.GetSaturation() * 100:0.#}%, {pixel.GetBrightness() * 100:0.#}%)")
    };

    // Compare in Oklab so that distance reflects perceived differences between sRGB colors.
    private static readonly (string Name, int Argb, Vector3 Lab)[] palette = Enum.GetValues<KnownColor>()
        .Select(Color.FromKnownColor)
        .Where(c => !c.IsSystemColor && c.A == 255)
        .DistinctBy(c => c.ToArgb())
        .Select(c => (Regex.Replace(c.Name, "(?<!^)([A-Z])", " $1"), c.ToArgb(), Oklab(c)))
        .ToArray();

    internal static string Name(Color pixel)
    {
        Vector3 sample = Oklab(pixel);
        var closest = palette.MinBy(entry => Vector3.DistanceSquared(entry.Lab, sample));
        return closest.Argb == pixel.ToArgb() ? closest.Name : "≈ " + closest.Name;
    }

    private static Vector3 Oklab(Color color)
    {
        static double Linear(byte channel)
        {
            double x = channel / 255.0;
            return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
        }
        double r = Linear(color.R), g = Linear(color.G), b = Linear(color.B);
        double l = Math.Cbrt(0.4122214708*r + 0.5363325363*g + 0.0514459929*b);
        double m = Math.Cbrt(0.2119034982*r + 0.6806995451*g + 0.1073969566*b);
        double s = Math.Cbrt(0.0883024619*r + 0.2817188376*g + 0.6299787005*b);
        return new Vector3((float)(0.2104542553*l + 0.7936177850*m - 0.0040720468*s),
            (float)(1.9779984951*l - 2.4285922050*m + 0.4505937099*s),
            (float)(0.0259040371*l + 0.7827717662*m - 0.8086757660*s));
    }

    // Keep the sample at the center of the lens even at the outermost desktop pixel.
    internal static void DrawCard(Graphics g, Bitmap desktop, Point point, Rectangle monitor,
        ColorFormat format, int radius, Font font, Font nameFont, float scale)
    {
        int S(int n) => (int)Math.Round(n * scale);
        Color pixel = desktop.GetPixel(point.X, point.Y);
        string name = Name(pixel), value = Value(pixel, format);
        const TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        int cell = Math.Max(1, S(72) / (2 * radius + 1));
        int lens = cell * (2 * radius + 1);
        int labelWidth = Math.Max(TextRenderer.MeasureText(g, name, nameFont, Size.Empty, flags).Width + S(20),
            TextRenderer.MeasureText(g, value, font, Size.Empty, flags).Width);
        int width = S(102) + Math.Max(S(144), labelWidth);
        int height = S(88);
        int x = point.X + S(20), y = point.Y + S(22);
        if (x + width > monitor.Right) x = point.X - S(20) - width;
        if (y + height > monitor.Bottom) y = point.Y - S(22) - height;
        x = Math.Clamp(x, monitor.Left, Math.Max(monitor.Left, monitor.Right - width));
        y = Math.Clamp(y, monitor.Top, Math.Max(monitor.Top, monitor.Bottom - height));
        CaptureChrome.DrawSurface(g, new Rectangle(x, y, width - 1, height - 1), S(10), Theme.Surface, Theme.Border);

        int lx = x + (S(88) - lens) / 2, ly = y + (height - lens) / 2;
        using var brush = new SolidBrush(pixel);
        for (int dy = -radius; dy <= radius; dy++)
        for (int dx = -radius; dx <= radius; dx++)
        {
            int sx = Math.Clamp(point.X + dx, 0, desktop.Width - 1);
            int sy = Math.Clamp(point.Y + dy, 0, desktop.Height - 1);
            brush.Color = desktop.GetPixel(sx, sy);
            g.FillRectangle(brush, lx + (dx + radius) * cell, ly + (dy + radius) * cell, cell, cell);
        }
        var center = new Rectangle(lx + radius * cell, ly + radius * cell, cell - 1, cell - 1);
        g.DrawRectangle(Pens.Black, Rectangle.Inflate(center, 1, 1));
        g.DrawRectangle(Pens.White, center);
        int left = x + S(90);
        CaptureChrome.DrawSurface(g, new Rectangle(left, y + S(24), S(14), S(14)), S(3), pixel, Theme.Muted);
        TextRenderer.DrawText(g, name, nameFont, new Rectangle(left + S(20), y + S(16), width - (left - x) - S(22), S(30)), Theme.Ink, flags);
        TextRenderer.DrawText(g, value, font, new Rectangle(left, y + S(44), width - (left - x), S(25)), Theme.Muted, flags);
    }
}
