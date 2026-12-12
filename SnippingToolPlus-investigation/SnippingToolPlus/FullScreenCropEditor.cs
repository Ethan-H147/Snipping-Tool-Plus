using System.Drawing.Drawing2D;

namespace SnippingToolPlus;

internal sealed partial class FullScreenCropEditor : Form
{
    private enum Drag { None, Draw, Move, Resize, Annotate }
    private readonly Bitmap original;
    private readonly OverlayToolbarButton confirm;
    private readonly ToolTip tip = new();
    private readonly Rectangle workArea;
    private Drag drag;
    private TextResizeEdges edges;
    private Rectangle startSelection;
    private Point anchor;
    private readonly List<Point> stroke = [];
    private readonly List<(Rectangle Selection, SnipAnnotation? Mark)> history = [];
    private int position;
    private Bitmap? annotated;
    private ToolbarGlyph tool = ToolbarGlyph.Crop;
    private bool editingText;
    private readonly TextBox textEntry = new() { Visible = false, AccessibleName = "Annotation text", PlaceholderText = "Type a label" };
    internal Rectangle Selection { get; private set; }

    internal FullScreenCropEditor(Bitmap original, Rectangle workArea)
    {
        this.original = original;
        this.workArea = workArea;
        Selection = new Rectangle(Point.Empty, original.Size);
        Text = "Edit fullscreen snip";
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
        confirm = new OverlayToolbarButton { Glyph = ToolbarGlyph.Check, AccessibleName = "Copy edited snip",
            DialogResult = DialogResult.OK };
        tip.SetToolTip(confirm, "Copy edited snip (Enter)");
        Controls.Add(confirm);
        Controls.Add(textEntry);
        textEntry.LostFocus += (_, _) => FinishText();
        BuildToolbar();
        AcceptButton = confirm;
    }

    private int S(int n) => Math.Max(1, (int)Math.Round(n * DeviceDpi / 96.0));

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Size = new Size(Math.Min(S(1000), workArea.Width * 4 / 5), Math.Min(S(720), workArea.Height * 4 / 5));
        Location = new Point(workArea.Left + (workArea.Width - Width) / 2, workArea.Top + (workArea.Height - Height) / 2);
        confirm.Bounds = new Rectangle(ClientSize.Width - S(60), ClientSize.Height - S(51), S(44), S(38));
        LayoutToolbar();
        Theme.Apply(this);
    }

    internal Bitmap CreateImage() => CaptureService.Crop(annotated ?? original, Selection);

    private void ApplyMark(SnipAnnotation mark)
    {
        annotated ??= (Bitmap)original.Clone();
        mark.Apply(annotated);
    }

    private void Commit(SnipAnnotation? mark = null)
    {
        if (mark is { IsValid: false }) return;
        if (mark != null) ApplyMark(mark);
        history.RemoveRange(position, history.Count - position);
        history.Add((Selection, mark));
        position++;
        RefreshTools();
        Invalidate();
    }

    private void Step(int delta)
    {
        if (drag != Drag.None || position + delta < 0 || position + delta > history.Count) return;
        // Replay marks on undo so even a blur is reversible without storing a bitmap per step.
        if (delta < 0 && history[position - 1].Mark != null)
        {
            annotated?.Dispose();
            annotated = null;
            for (int i = 0; i < position - 1; i++)
                if (history[i].Mark is { } mark) ApplyMark(mark);
        }
        else if (delta > 0 && history[position].Mark is { } next) ApplyMark(next);
        position += delta;
        Selection = position == 0 ? new Rectangle(Point.Empty, original.Size) : history[position - 1].Selection;
        RefreshTools();
        Invalidate();
    }

    private float StrokeWidth => Math.Max(1, thickness * S(3) * original.Width / (float)ImageBounds.Width);
    private SnipAnnotation CurrentMark() => new(tool, stroke.ToArray(), Ink, StrokeWidth);

    private void BeginText(Point location)
    {
        var bounds = ImageBounds;
        int width = Math.Min(S(230), bounds.Width);
        int x = Math.Clamp(location.X, bounds.Left, bounds.Right - Math.Min(width, S(70)));
        int y = Math.Clamp(location.Y, bounds.Top, Math.Max(bounds.Top, bounds.Bottom - textEntry.Height));
        anchor = SourcePoint(new Point(x, y));
        textEntry.Bounds = new Rectangle(x, y, Math.Min(width, bounds.Right - x), textEntry.Height);
        textEntry.Clear();
        editingText = true;
        textEntry.Visible = true;
        textEntry.Focus();
    }

    private void FinishText(bool discard = false)
    {
        if (!editingText) return;
        // Hiding a focused textbox synchronously fires LostFocus.
        editingText = false;
        var label = textEntry.Text;
        textEntry.Visible = false;
        if (!discard) Commit(new SnipAnnotation(ToolbarGlyph.Text, [anchor], Ink, StrokeWidth, label));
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
        g.DrawImage(annotated ?? original, image, new Rectangle(Point.Empty, original.Size), GraphicsUnit.Pixel);
        if (drag == Drag.Annotate)
        {
            var preview = g.Save();
            g.SetClip(image);
            g.TranslateTransform(image.X, image.Y);
            g.ScaleTransform(image.Width / (float)original.Width, image.Height / (float)original.Height);
            CurrentMark().Draw(g);
            g.Restore(preview);
        }
        var state = g.Save();
        g.ExcludeClip(frame);
        using var shade = new SolidBrush(Color.FromArgb(145, Color.Black));
        g.FillRectangle(shade, image);
        g.Restore(state);
        using var outline = new Pen(Color.White, S(1));
        using var shadow = new Pen(Color.FromArgb(160, Color.Black), S(3));
        g.DrawRectangle(shadow, frame);
        g.DrawRectangle(outline, frame);
        if (tool != ToolbarGlyph.Crop) return;
        int handle = S(7);
        foreach (int x in new[] { frame.Left, frame.Right })
            foreach (int y in new[] { frame.Top, frame.Bottom })
                g.FillRectangle(Brushes.White, x - handle / 2, y - handle / 2, handle, handle);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        FinishText();
        if (tool != ToolbarGlyph.Crop)
        {
            if (!Frame.Contains(e.Location)) return;
            if (tool == ToolbarGlyph.Text) { BeginText(e.Location); return; }
            anchor = SourcePoint(e.Location);
            stroke.Clear();
            stroke.Add(anchor);
            drag = Drag.Annotate;
            Capture = true;
            Invalidate();
            return;
        }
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
        if (drag == Drag.Annotate)
        {
            p = new Point(Math.Clamp(p.X, Selection.Left, Selection.Right), Math.Clamp(p.Y, Selection.Top, Selection.Bottom));
            if (tool != ToolbarGlyph.Pen && stroke.Count > 1) stroke[1] = p;
            else if (stroke[^1] != p) stroke.Add(p);
            Invalidate(ImageBounds);
            return;
        }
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
        if (tool != ToolbarGlyph.Crop)
        {
            Cursor = !Frame.Contains(e.Location) ? Cursors.Default : tool == ToolbarGlyph.Text ? Cursors.IBeam : Cursors.Cross;
            return;
        }
        Cursor = ScreenTextOverlay.ResizeCursor(ScreenTextOverlay.HitEdges(Frame, e.Location, S(6))) ??
            (Selection.Size != original.Size && Frame.Contains(e.Location) ? Cursors.SizeAll :
             ImageBounds.Contains(e.Location) ? Cursors.Cross : Cursors.Default);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || drag == Drag.None) return;
        Adjust(e.Location);
        bool drawing = drag == Drag.Annotate;
        drag = Drag.None;
        Capture = false;
        if (drawing) Commit(CurrentMark());
        else if (Selection != startSelection) Commit();
        Invalidate();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture && drag != Drag.None)
        {
            if (drag != Drag.Annotate) Selection = startSelection;
            drag = Drag.None;
            Invalidate();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keys)
    {
        if (editingText)
        {
            if (keys is not (Keys.Escape or Keys.Enter)) return base.ProcessCmdKey(ref msg, keys);
            FinishText(keys == Keys.Escape);
            return true;
        }
        if (keys == Keys.Escape) { DialogResult = DialogResult.Cancel; return true; }
        if (drag != Drag.None) return keys == Keys.Enter || base.ProcessCmdKey(ref msg, keys);
        if (keys == (Keys.Control | Keys.Z)) { Step(-1); return true; }
        if (keys == (Keys.Control | Keys.Y) || keys == (Keys.Control | Keys.Shift | Keys.Z)) { Step(1); return true; }
        if (keys == Keys.Enter) { if (pin.Focused) pin.PerformClick(); else confirm.PerformClick(); return true; }
        return base.ProcessCmdKey(ref msg, keys);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { tip.Dispose(); annotated?.Dispose(); }
        base.Dispose(disposing);
    }
}
