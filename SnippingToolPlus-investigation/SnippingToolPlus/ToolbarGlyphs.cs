using System.Drawing.Drawing2D;

namespace SnippingToolPlus;

internal enum ToolbarGlyph { None, Back, Copy, More, Close, SaveCopy, ExtractText, Eyedropper, Check, Scan }

internal static class ToolbarGlyphs
{
    internal static void DrawLabel(Graphics graphics, ToolbarGlyph glyph, string label, Font font,
        Rectangle button, Color ink, float scale)
    {
        const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
        int textWidth = TextRenderer.MeasureText(graphics, label, font, Size.Empty, flags).Width;
        float height = 20 * scale;
        float width = (glyph == ToolbarGlyph.SaveCopy ? 36 : 20) * scale;
        float gap = 7 * scale;
        float left = button.Left + (button.Width - width - gap - textWidth) / 2;
        Draw(graphics, glyph, new RectangleF(left, button.Top + (button.Height - height) / 2, width, height), ink);
        int textLeft = (int)Math.Round(left + width + gap);
        TextRenderer.DrawText(graphics, label, font, new Rectangle(textLeft, button.Y, textWidth + 1, button.Height), ink, flags);
    }

    // A 20-unit stroke grid, scaled to physical pixels without relying on a symbol font.
    internal static void Draw(Graphics graphics, ToolbarGlyph glyph, RectangleF bounds, Color color)
    {
        if (glyph == ToolbarGlyph.None) return;
        var state = graphics.Save();
        try
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.TranslateTransform(bounds.X, bounds.Y);
            graphics.ScaleTransform(bounds.Width / (glyph == ToolbarGlyph.SaveCopy ? 36 : 20), bounds.Height / 20);
            using var stroke = new Pen(color, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            switch (glyph)
            {
                case ToolbarGlyph.Scan:
                    stroke.Width = 1.6f;
                    graphics.DrawLines(stroke, [new PointF(2, 7), new PointF(2, 3), new PointF(6, 3)]);
                    graphics.DrawLines(stroke, [new PointF(14, 3), new PointF(18, 3), new PointF(18, 7)]);
                    graphics.DrawLines(stroke, [new PointF(18, 13), new PointF(18, 17), new PointF(14, 17)]);
                    graphics.DrawLines(stroke, [new PointF(6, 17), new PointF(2, 17), new PointF(2, 13)]);
                    for (int x = 6; x <= 14; x += 4)
                        graphics.DrawLine(stroke, x, 7, x, 13);
                    break;
                case ToolbarGlyph.Check:
                    stroke.Width = 2;
                    graphics.DrawLines(stroke, [new PointF(3, 10), new PointF(8, 15), new PointF(17, 5)]);
                    break;
                case ToolbarGlyph.Back:
                    graphics.DrawLine(stroke, 4, 10, 16, 10);
                    graphics.DrawLines(stroke, [new PointF(9, 5), new PointF(4, 10), new PointF(9, 15)]);
                    break;
                case ToolbarGlyph.Close:
                    graphics.DrawLine(stroke, 5, 5, 15, 15);
                    graphics.DrawLine(stroke, 15, 5, 5, 15);
                    break;
                case ToolbarGlyph.More:
                    using (var dot = new Pen(color, 2.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        foreach (float x in new[] { 4f, 10f, 16f }) graphics.DrawLine(dot, x, 10, x + .05f, 10);
                    break;
                case ToolbarGlyph.Eyedropper:
                    graphics.DrawLines(stroke, [new PointF(11.5f, 6), new PointF(4, 13.5f), new PointF(3, 17),
                        new PointF(6.5f, 16), new PointF(14, 8.5f)]);
                    graphics.DrawLine(stroke, 10, 4.5f, 15.5f, 10);
                    graphics.DrawLines(stroke, [new PointF(12, 6), new PointF(15.5f, 2.5f),
                        new PointF(17.5f, 4.5f), new PointF(14, 8)]);
                    break;
                case ToolbarGlyph.ExtractText:
                    stroke.Width = 1.45f;
                    graphics.DrawLine(stroke, 7, 2, 7.5f, 4.2f);
                    graphics.DrawLine(stroke, 1.4f, 4.2f, 13, 4.2f);
                    graphics.DrawBezier(stroke, 10.8f, 4.5f, 10.2f, 8.5f, 7.2f, 11.8f, 1.7f, 14);
                    graphics.DrawBezier(stroke, 3.8f, 6.5f, 4.8f, 9, 7.6f, 11.7f, 10.1f, 12.7f);
                    graphics.DrawLines(stroke, [new PointF(9.5f, 18), new PointF(14.2f, 7), new PointF(18.8f, 18)]);
                    graphics.DrawLine(stroke, 11.1f, 14.3f, 17.2f, 14.3f);
                    break;
                case ToolbarGlyph.SaveCopy:
                    graphics.DrawPolygon(stroke, [new PointF(2, 3), new PointF(13, 3), new PointF(17, 7),
                        new PointF(17, 17), new PointF(2, 17)]);
                    graphics.DrawLines(stroke, [new PointF(5, 3), new PointF(5, 7.5f),
                        new PointF(12, 7.5f), new PointF(12, 3)]);
                    graphics.DrawLines(stroke, [new PointF(5.5f, 17), new PointF(5.5f, 11.5f),
                        new PointF(13.5f, 11.5f), new PointF(13.5f, 17)]);
                    Draw(graphics, ToolbarGlyph.Copy, new RectangleF(19, 1, 17, 18), color);
                    break;
                case ToolbarGlyph.Copy:
                    using (var rear = new GraphicsPath())
                    {
                        rear.AddLine(7, 6, 5, 6); rear.AddBezier(5, 6, 3, 6, 3, 7, 3, 8);
                        rear.AddLine(3, 8, 3, 16); rear.AddBezier(3, 16, 3, 18, 4, 18, 5, 18);
                        rear.AddLine(5, 18, 11, 18); rear.AddBezier(11, 18, 13, 18, 13, 17, 13, 16);
                        rear.AddLine(13, 16, 13, 14);
                        graphics.DrawPath(stroke, rear);
                    }
                    using (var front = Theme.RoundedRectangle(new Rectangle(7, 2, 10, 12), 2))
                        graphics.DrawPath(stroke, front);
                    break;
            }
        }
        finally { graphics.Restore(state); }
    }
}
