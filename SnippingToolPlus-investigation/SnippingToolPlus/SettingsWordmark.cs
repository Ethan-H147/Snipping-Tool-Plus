using System.Drawing.Drawing2D;

namespace SnippingToolPlus;

internal sealed class SettingsWordmark : Control
{
    internal static readonly Color Navy = Color.FromArgb(3, 21, 62);
    internal static readonly Color Blue = Color.FromArgb(0, 107, 255);

    internal SettingsWordmark()
    {
        AccessibleName = "Snipping Tool+";
        AccessibleRole = AccessibleRole.Graphic;
        TabStop = false;
        DoubleBuffered = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        float scale = Height / 124f;
        g.ScaleTransform(scale, scale);
        g.TranslateTransform(-30, -47);
        DrawLogo(g, Theme.IsDark);
    }

    // All outlines share the coordinate system of the supplied 685 x 204 logo.
    // Retain the original letter shapes and spacing independently of installed fonts.
    internal static void DrawLogo(Graphics g, bool dark)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        using var ink = new SolidBrush(dark ? Color.FromArgb(239, 244, 255) : Navy);
        using var blue = new SolidBrush(dark ? Color.FromArgb(72, 156, 255) : Blue);
        DrawSymbol(g, ink, blue);
        DrawLettering(g, ink);
        DrawPlus(g, blue, 641.7f, 106.3f, 40, 10.8f, 3);
    }

    internal static void DrawSymbol(Graphics g, Brush ink, Brush blue)
    {
        // The outside of the elbow has a 16px radius. The inside has a small fillet.
        using var corner = new GraphicsPath();
        corner.AddBezier(33.2f, 93.6f, 33.2f, 104, 49, 104, 49, 93.6f);
        corner.AddLine(49, 93.6f, 49, 73.3f);
        corner.AddBezier(49, 73.3f, 49, 71.9f, 49.6f, 71.3f, 51, 71.3f);
        corner.AddLine(51, 71.3f, 73, 71.3f);
        corner.AddBezier(73, 71.3f, 83.5f, 71.3f, 83.5f, 55.6f, 73, 55.6f);
        corner.AddLine(73, 55.6f, 49.2f, 55.6f);
        corner.AddBezier(49.2f, 55.6f, 39.6f, 55.6f, 33.2f, 62, 33.2f, 71.6f);
        corner.CloseFigure();
        g.FillPath(ink, corner);
        using var vertical = new Matrix(1, 0, 0, -1, 0, 219.9f);
        corner.Transform(vertical);
        g.FillPath(ink, corner);
        using var horizontal = new Matrix(-1, 0, 0, 1, 180.8f, 0);
        corner.Transform(horizontal);
        g.FillPath(ink, corner);
        DrawPlus(g, blue, 124, 77.5f, 49.7f, 13.2f, 4.1f);
    }

    // Flat ends with individually rounded corners, not semicircular line caps.
    private static void DrawPlus(Graphics g, Brush brush, float x, float y, float span, float weight, float radius)
    {
        using var arm = new GraphicsPath();
        float l = x - span / 2, t = y - weight / 2, d = 2 * radius;
        arm.AddArc(l, t, d, d, 180, 90);
        arm.AddArc(l + span - d, t, d, d, 270, 90);
        arm.AddArc(l + span - d, t + weight - d, d, d, 0, 90);
        arm.AddArc(l, t + weight - d, d, d, 90, 90);
        arm.CloseFigure();
        g.FillPath(brush, arm);
        using var turn = new Matrix();
        turn.RotateAt(90, new PointF(x, y));
        arm.Transform(turn);
        g.FillPath(brush, arm);
    }

    private static void DrawLettering(Graphics g, Brush brush)
    {
        using var s = new GraphicsPath();
        s.AddBeziers(new PointF[] {
            new(211.8f, 83.6f), new(207, 80.2f), new(200.3f, 78.2f), new(193.2f, 78.2f),
            new(181.1f, 78.2f), new(173.9f, 84.5f), new(173.9f, 93.7f),
            new(173.9f, 103.1f), new(180, 106.4f), new(191.5f, 109.2f),
            new(198.8f, 111), new(201.2f, 112.3f), new(201.2f, 115.4f),
            new(201.2f, 118.6f), new(198.1f, 120.6f), new(192.7f, 120.6f),
            new(187.1f, 120.6f), new(182, 118.4f), new(177.4f, 114.7f) });
        s.AddBeziers(new PointF[] {
            new(172.4f, 123.5f), new(177.8f, 128.2f), new(185.4f, 130.8f), new(192.7f, 130.8f),
            new(205.6f, 130.8f), new(213, 124.4f), new(213, 114.7f),
            new(213, 105.6f), new(206.8f, 101.9f), new(195.2f, 99.1f),
            new(187.6f, 97.2f), new(185.4f, 96.2f), new(185.4f, 93.1f),
            new(185.4f, 90.1f), new(188.3f, 88.3f), new(193.2f, 88.3f),
            new(198, 88.3f), new(202.6f, 90.1f), new(206.6f, 92.6f) });
        s.CloseFigure();
        g.FillPath(brush, s);

        foreach (float x in new[] { 218.3f, 383.5f })
        {
            using var n = new GraphicsPath();
            n.AddLines([new PointF(x, 130), new PointF(x, 92.5f), new PointF(x + 10.5f, 92.5f), new PointF(x + 10.5f, 97)]);
            n.AddBezier(x + 10.5f, 97, x + 17.8f, 88.1f, x + 36.2f, 90, x + 36.2f, 107.4f);
            n.AddLines([new PointF(x + 36.2f, 107.4f), new PointF(x + 36.2f, 130), new PointF(x + 25.4f, 130), new PointF(x + 25.4f, 109)]);
            n.AddBezier(x + 25.4f, 109, x + 25.4f, 98.5f, x + 10.9f, 99.1f, x + 10.9f, 109.8f);
            n.AddLine(x + 10.9f, 109.8f, x + 10.9f, 130);
            n.CloseFigure();
            g.FillPath(brush, n);
        }
        foreach (float x in new[] { 261.1f, 365.8f })
        {
            g.FillEllipse(brush, x - 1, 74, 12.9f, 12.5f);
            g.FillRectangle(brush, x, 92.5f, 10.9f, 37.5f);
        }
        foreach (float x in new[] { 278.8f, 321.8f })
        {
            using var p = new GraphicsPath();
            p.AddLines([new PointF(x, 144.6f), new PointF(x, 92.5f), new PointF(x + 10.5f, 92.5f), new PointF(x + 10.5f, 96.4f)]);
            p.AddBezier(x + 10.5f, 96.4f, x + 20, 86.8f, x + 39.9f, 92.4f, x + 39.9f, 111.2f);
            p.AddBezier(x + 39.9f, 111.2f, x + 39.9f, 129.7f, x + 20.4f, 136, x + 11, 126.2f);
            p.AddLine(x + 11, 126.2f, x + 11, 144.6f);
            p.CloseFigure();
            p.AddEllipse(x + 10.6f, 101.7f, 18.4f, 19.2f);
            g.FillPath(brush, p);
        }
        using var descender = new GraphicsPath();
        descender.AddLines([new PointF(453.4f, 96.4f), new PointF(453.4f, 92.5f), new PointF(464, 92.5f), new PointF(464, 126)]);
        descender.AddBezier(464, 126, 464, 146.7f, 441.5f, 150.4f, 426, 140.8f);
        descender.AddBezier(430.4f, 132.4f, 440.9f, 139.4f, 453.2f, 138, 453.2f, 126.1f);
        descender.AddLine(453.2f, 126.1f, 453.2f, 124.4f);
        descender.AddBezier(453.2f, 124.4f, 443.9f, 133.4f, 423.7f, 128, 423.7f, 110.2f);
        descender.AddBezier(423.7f, 110.2f, 423.7f, 92.7f, 443.5f, 86.7f, 453.4f, 96.4f);
        descender.CloseFigure();
        descender.AddEllipse(434.5f, 101.4f, 19, 18);
        g.FillPath(brush, descender);

        g.FillRectangle(brush, 479.8f, 79, 41.8f, 9.8f);
        g.FillRectangle(brush, 495, 88, 11.5f, 42);
        foreach (float x in new[] { 515.2f, 558.7f })
        {
            using var o = new GraphicsPath();
            o.AddEllipse(x, 91.8f, 40, 39);
            o.AddEllipse(x + 10.8f, 101.6f, 18.4f, 19.4f);
            g.FillPath(brush, o);
        }
        g.FillRectangle(brush, 603.3f, 77.3f, 11.1f, 52.7f);
    }
}
