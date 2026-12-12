using System.Drawing.Drawing2D;
using System.Drawing.Imaging.Effects;

namespace SnippingToolPlus;

// Coordinates and stroke sizes are in the frozen screenshot's pixels.
internal sealed record SnipAnnotation(ToolbarGlyph Tool, Point[] Points, Color Color, float Width, string Text = "")
{
    private Rectangle Bounds => Rectangle.FromLTRB(Math.Min(Points[0].X, Points[^1].X), Math.Min(Points[0].Y, Points[^1].Y),
        Math.Max(Points[0].X, Points[^1].X), Math.Max(Points[0].Y, Points[^1].Y));

    internal bool IsValid => Tool switch
    {
        ToolbarGlyph.Text => !string.IsNullOrWhiteSpace(Text),
        ToolbarGlyph.Pen => true,
        ToolbarGlyph.Arrow => Points[0] != Points[^1],
        _ => Bounds.Width > 0 && Bounds.Height > 0
    };

    internal void Apply(Bitmap target)
    {
        if (Tool == ToolbarGlyph.Blur)
        {
            using var blur = new BlurEffect(Math.Clamp(Width * 6, 8, 80), false);
            target.ApplyEffect(blur, Bounds);
            return;
        }
        using var graphics = Graphics.FromImage(target);
        Draw(graphics);
    }

    internal void Draw(Graphics graphics)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color, Width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var brush = new SolidBrush(Color);
        var a = Points[0];
        var b = Points[^1];
        switch (Tool)
        {
            case ToolbarGlyph.Pen:
                if (Points.Length > 1) graphics.DrawLines(pen, Points);
                else graphics.FillEllipse(brush, a.X - Width / 2, a.Y - Width / 2, Width, Width);
                break;
            case ToolbarGlyph.Arrow:
                if (a == b) break;
                float angle = MathF.Atan2(b.Y - a.Y, b.X - a.X);
                float length = Math.Min(Width * 5, .48f * new System.Numerics.Vector2(b.X - a.X, b.Y - a.Y).Length());
                PointF Wing(float offset) => new(b.X - length * MathF.Cos(angle + offset), b.Y - length * MathF.Sin(angle + offset));
                graphics.DrawLine(pen, a, b);
                graphics.DrawLines(pen, [Wing(-.55f), new PointF(b.X, b.Y), Wing(.55f)]);
                break;
            case ToolbarGlyph.Rectangle:
                graphics.DrawRectangle(pen, Bounds);
                break;
            case ToolbarGlyph.Highlight:
                brush.Color = Color.FromArgb(100, Color);
                graphics.FillRectangle(brush, Bounds);
                break;
            case ToolbarGlyph.Blur:
                // Only run the effect on release, never for each mouse movement.
                pen.DashStyle = DashStyle.Dash;
                pen.Color = Color.White;
                brush.Color = Color.FromArgb(90, Color.Black);
                graphics.FillRectangle(brush, Bounds);
                graphics.DrawRectangle(pen, Bounds);
                break;
            case ToolbarGlyph.Text:
                using (var font = new Font(Theme.FontFamily, Width * 6, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    graphics.DrawString(Text, font, brush, a, StringFormat.GenericTypographic);
                }
                break;
        }
    }
}
