using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace SnippingToolPlus;

internal sealed class PinnedSnip : Form
{
    private const int UndoMilliseconds = 1000;
    private readonly Bitmap image;
    private readonly CloseButton dismiss = new();
    private readonly ActionButton undo = new() { Text = "Undo", Visible = false };
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 33 };
    private readonly Stopwatch elapsed = new();
    private Rectangle savedBounds;
    private Point dragOffset;

    // Each pin owns its crop independently of the editor and the tray's last capture.
    internal PinnedSnip(Bitmap image, Rectangle workArea)
    {
        this.image = image;
        Text = "Pinned snip";
        Font = Theme.MakeFont();
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        ResizeRedraw = true;
        Cursor = Cursors.SizeAll;
        Controls.AddRange([dismiss, undo]);
        dismiss.Click += (_, _) => Dismiss();
        undo.Click += (_, _) => RestorePin();
        timer.Tick += (_, _) =>
        {
            if (elapsed.ElapsedMilliseconds >= UndoMilliseconds) Close();
            else Invalidate();
        };

        Location = workArea.Location;
        _ = Handle;
        double fit = Math.Min(1, Fit(workArea) * .45);
        var size = ScaledSize(fit);
        Bounds = new Rectangle(workArea.Right - size.Width - S(24), workArea.Top + S(24), size.Width, size.Height);
    }

    protected override bool ShowWithoutActivation => true;
    private int S(int units) => LogicalToDeviceUnits(units);
    private double Fit(Rectangle area) => Math.Min((double)area.Width / image.Width, (double)area.Height / image.Height);
    private Size ScaledSize(double scale) => new(Math.Max(S(72), (int)Math.Round(image.Width * scale)) + 2,
        Math.Max(S(44), (int)Math.Round(image.Height * scale)) + 2);

    private void Dismiss()
    {
        if (elapsed.IsRunning) return;
        savedBounds = Bounds;
        var area = Screen.FromControl(this).WorkingArea;
        dismiss.Hide();
        Cursor = Cursors.Default;
        undo.BackColor = Theme.Surface;
        elapsed.Restart();
        Bounds = new Rectangle(Math.Max(area.Left, Right - S(190)), Math.Clamp(Top, area.Top, area.Bottom - S(48)),
            S(190), S(48));
        undo.Show();
        undo.Focus();
        timer.Start();
        Invalidate();
    }

    private void RestorePin()
    {
        if (!elapsed.IsRunning) return;
        if (elapsed.ElapsedMilliseconds >= UndoMilliseconds) { Close(); return; }
        timer.Stop();
        elapsed.Reset();
        undo.Hide();
        Cursor = Cursors.SizeAll;
        Bounds = savedBounds;
        dismiss.Show();
        // Repaint the transparent button against the restored image as well.
        Invalidate(true);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        dismiss.Bounds = new Rectangle(ClientSize.Width - S(32), S(4), S(28), S(28));
        // Zoom changes the image under the button even when its own size stays the same.
        dismiss.Invalidate();
        undo.Bounds = new Rectangle(ClientSize.Width - S(76), S(7), S(68), S(32));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || elapsed.IsRunning) return;
        dragOffset = e.Location;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!Capture || e.Button != MouseButtons.Left || elapsed.IsRunning) return;
        Location = new Point(Left + e.X - dragOffset.X, Top + e.Y - dragOffset.Y);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || elapsed.IsRunning) return;
        Capture = false;
        // Keep the close button reachable even after dragging onto a smaller display.
        var area = Screen.FromRectangle(Bounds).WorkingArea;
        Location = new Point(Math.Clamp(Left, area.Left + S(36) - Width, area.Right - Width),
            Math.Clamp(Top, area.Top, area.Bottom - S(36)));
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (elapsed.IsRunning) return;
        var area = Screen.FromControl(this).WorkingArea;
        double max = Fit(area) * .95;
        double min = Math.Min(max, Math.Min(1, S(120) / (double)Math.Max(image.Width, image.Height)));
        double scale = Math.Clamp(Fit(Rectangle.Inflate(ClientRectangle, -1, -1)) * Math.Pow(1.15, e.Delta / 120d), min, max);
        var size = ScaledSize(scale);
        int x = Left + (int)Math.Round(e.X * (1 - size.Width / (double)Width));
        int y = Top + (int)Math.Round(e.Y * (1 - size.Height / (double)Height));
        Bounds = new Rectangle(Math.Clamp(x, area.Left, Math.Max(area.Left, area.Right - size.Width)),
            Math.Clamp(y, area.Top, Math.Max(area.Top, area.Bottom - size.Height)), size.Width, size.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        using var surface = new SolidBrush(Theme.Surface);
        g.FillRectangle(surface, ClientRectangle);
        using var edge = new Pen(Theme.Border);
        g.DrawRectangle(edge, 0, 0, Width - 1, Height - 1);
        if (elapsed.IsRunning)
        {
            TextRenderer.DrawText(g, "Pin closed", Font, new Rectangle(S(14), 0, undo.Left - S(14), Height),
                Theme.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            float remaining = Math.Max(0, 1 - elapsed.ElapsedMilliseconds / (float)UndoMilliseconds);
            using var progress = new SolidBrush(Theme.Muted);
            g.FillRectangle(progress, 1, Height - S(3), (Width - 2) * remaining, S(2));
            return;
        }

        double scale = Fit(Rectangle.Inflate(ClientRectangle, -1, -1));
        int w = Math.Max(1, (int)Math.Round(image.Width * scale));
        int h = Math.Max(1, (int)Math.Round(image.Height * scale));
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(image, new Rectangle((Width - w) / 2, (Height - h) / 2, w, h),
            new Rectangle(Point.Empty, image.Size), GraphicsUnit.Pixel);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { timer.Dispose(); image.Dispose(); }
        base.Dispose(disposing);
    }

    private sealed class CloseButton : Button
    {
        internal CloseButton()
        {
            AccessibleName = "Close pinned snip";
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            FlatAppearance.MouseOverBackColor = Color.Transparent;
            FlatAppearance.MouseDownBackColor = Color.Transparent;
            BackColor = Color.Transparent;
            DoubleBuffered = true;
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Width <= 0 || Height <= 0) return;
            // Clip the native button, including its background and hit area, to the circle.
            using var circle = new GraphicsPath();
            circle.AddEllipse(ClientRectangle);
            Region = new Region(circle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Undo can leave the pointer directly over the X. Keep the same muted appearance.
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var fill = new SolidBrush(Color.FromArgb(112, 24, 26, 30));
            e.Graphics.FillEllipse(fill, Rectangle.Inflate(ClientRectangle, -1, -1));
            int inset = LogicalToDeviceUnits(5);
            ToolbarGlyphs.Draw(e.Graphics, ToolbarGlyph.Close, Rectangle.Inflate(ClientRectangle, -inset, -inset), Theme.Gray(226));
        }
    }
}
