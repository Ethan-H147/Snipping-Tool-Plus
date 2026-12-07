using System.Drawing.Drawing2D;

namespace SnippingToolPlus;

internal sealed class FullScreenCropEditor : Form
{
    private enum Drag { None, Draw, Move, Resize }
    private readonly Bitmap original;
    private readonly OverlayToolbarButton confirm;
    private readonly ToolTip tip = new();
    private readonly Rectangle workArea;
    private Drag drag;
    private TextResizeEdges edges;
    private Rectangle startSelection;
    private Point anchor;
    internal Rectangle Selection { get; private set; }

    internal FullScreenCropEditor(Bitmap original, Rectangle workArea)
    {
        this.original = original;
        this.workArea = workArea;
        Selection = new Rectangle(Point.Empty, original.Size);
        Text = "Crop fullscreen snip";
        Font = Theme.MakeFont();
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        Location = workArea.Location;
        DoubleBuffered = true;
        BackColor = Theme.Background;
        confirm = new OverlayToolbarButton { Glyph = ToolbarGlyph.Check, AccessibleName = "Copy adjusted crop",
            DialogResult = DialogResult.OK };
        tip.SetToolTip(confirm, "Copy crop (Enter)");
        Controls.Add(confirm);
        AcceptButton = confirm;
    }

    private int S(int n) => Math.Max(1, (int)Math.Round(n * DeviceDpi / 96.0));

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Size = new Size(Math.Min(S(1000), workArea.Width * 4 / 5), Math.Min(S(720), workArea.Height * 4 / 5));
        Location = new Point(workArea.Left + (workArea.Width - Width) / 2, workArea.Top + (workArea.Height - Height) / 2);
        confirm.Bounds = new Rectangle(ClientSize.Width - S(60), ClientSize.Height - S(51), S(44), S(38));
        Theme.Apply(this);
    }

    internal Rectangle ImageBounds
    {
        get
        {
            int pad = S(16), footer = S(62);
            int width = Math.Max(1, ClientSize.Width - 2 * pad), height = Math.Max(1, ClientSize.Height - pad - footer);
            double scale = Math.Min(width / (double)original.Width, height / (double)original.Height);
            int w = Math.Max(1, (int)Math.Round(original.Width * scale)), h = Math.Max(1, (int)Math.Round(original.Height * scale));
            return new Rectangle(pad + (width - w) / 2, pad + (height - h) / 2, w, h);
        }
    }

    private Point SourcePoint(Point p)
    {
        var b = ImageBounds;
        return new Point(Math.Clamp((int)Math.Round((p.X - b.X) * (double)original.Width / b.Width), 0, original.Width),
            Math.Clamp((int)Math.Round((p.Y - b.Y) * (double)original.Height / b.Height), 0, original.Height));
    }

    private Rectangle Frame
    {
        get
        {
            var b = ImageBounds;
            int X(int x) => b.X + (int)Math.Round(x * (double)b.Width / original.Width);
            int Y(int y) => b.Y + (int)Math.Round(y * (double)b.Height / original.Height);
            return Rectangle.FromLTRB(X(Selection.Left), Y(Selection.Top), X(Selection.Right), Y(Selection.Bottom));
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var image = ImageBounds;
        var frame = Frame;
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        g.DrawImage(original, image, new Rectangle(Point.Empty, original.Size), GraphicsUnit.Pixel);
        var state = g.Save();
        g.ExcludeClip(frame);
        using var shade = new SolidBrush(Color.FromArgb(145, Color.Black));
        g.FillRectangle(shade, image);
        g.Restore(state);
        using var outline = new Pen(Color.White, S(1));
        using var shadow = new Pen(Color.FromArgb(160, Color.Black), S(3));
        g.DrawRectangle(shadow, frame);
        g.DrawRectangle(outline, frame);
        int handle = S(7);
        foreach (int x in new[] { frame.Left, frame.Right })
            foreach (int y in new[] { frame.Top, frame.Bottom })
                g.FillRectangle(Brushes.White, x - handle / 2, y - handle / 2, handle, handle);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        edges = ScreenTextOverlay.HitEdges(Frame, e.Location, S(6));
        if (edges == TextResizeEdges.None && !ImageBounds.Contains(e.Location)) return;
        anchor = SourcePoint(e.Location);
        startSelection = Selection;
        drag = edges != TextResizeEdges.None ? Drag.Resize :
            Selection.Size != original.Size && Frame.Contains(e.Location) ? Drag.Move : Drag.Draw;
        Capture = true;
    }

    private void Adjust(Point point)
    {
        var p = SourcePoint(point);
        int dx = p.X - anchor.X, dy = p.Y - anchor.Y;
        if (drag == Drag.Move) Selection = SelectionGeometry.Move(startSelection, dx, dy, original.Size);
        else if (drag == Drag.Resize) Selection = ScreenTextOverlay.ResizeRegion(startSelection, edges, dx, dy, original.Size);
        else if (drag == Drag.Draw)
        {
            var drawn = CaptureService.SelectionBetween(anchor, p, original.Size);
            if (drawn.Width > 0 && drawn.Height > 0) Selection = drawn;
        }
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Capture && drag != Drag.None) { Adjust(e.Location); return; }
        Cursor = ScreenTextOverlay.ResizeCursor(ScreenTextOverlay.HitEdges(Frame, e.Location, S(6))) ??
            (Selection.Size != original.Size && Frame.Contains(e.Location) ? Cursors.SizeAll :
             ImageBounds.Contains(e.Location) ? Cursors.Cross : Cursors.Default);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || drag == Drag.None) return;
        Adjust(e.Location);
        Capture = false;
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture) drag = Drag.None;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keys)
    {
        if (keys == Keys.Escape) { DialogResult = DialogResult.Cancel; return true; }
        return base.ProcessCmdKey(ref msg, keys);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) tip.Dispose();
        base.Dispose(disposing);
    }
}
