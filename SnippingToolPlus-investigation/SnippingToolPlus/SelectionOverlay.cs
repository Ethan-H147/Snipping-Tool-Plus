using System.Drawing.Drawing2D;

namespace SnippingToolPlus;

internal sealed class SelectionOverlay : Form
{
    internal static readonly (string Label, ToolbarGlyph Glyph, AppAction Action, int Width)[] Commands =
    [
        ("Copy", ToolbarGlyph.Copy, AppAction.CopySnip, 90),
        ("Save + copy", ToolbarGlyph.SaveCopy, AppAction.SaveSnip, 148),
        ("Text", ToolbarGlyph.ExtractText, AppAction.ExtractText, 82),
        ("Color", ToolbarGlyph.Eyedropper, AppAction.PickColor, 88),
        ("Scan", ToolbarGlyph.Scan, AppAction.ScanCode, 82)
    ];
    private const int PickerWidth = 198;
    private const int GroupGap = 8;
    private int S(int units) => (int)Math.Round(units * DeviceDpi / 96f);

    private readonly Bitmap desktop;
    private CaptureMode mode;
    private readonly Font colorNameFont = Theme.MakeFont(11, true);
    private ColorFormat format;
    private int lensRadius = 4;
    internal string? PickedValue { get; private set; }
    private readonly AppSettings preferences;
    private Point anchor;
    private Point pointer;
    private Point previousPointer;
    private bool dragging;
    private bool spaceDown;
    private bool keyboardPlacement;
    private readonly List<Point> points = [];
    private readonly ShapePicker shapePicker;
    private readonly Rectangle fullScreen;
    private readonly List<DesktopWindow> windows;
    private readonly Dictionary<Rectangle, List<Rectangle>> sections = [];
    private readonly HashSet<Rectangle> selectedSections = [];
    private Rectangle hoveredSection;
    private readonly OverlayToolbarButton captureSections;
    private bool SelectingSections => Shape == CaptureShape.Section && mode != CaptureMode.Color;
    private bool PickingPane => Shape is CaptureShape.Section or CaptureShape.ScrollSection;
    private bool SelectsOnHover => Shape == CaptureShape.Window || PickingPane;
    internal Point? ScrollPoint { get; private set; }
    internal nint SelectedWindow { get; private set; }
    public CaptureShape Shape => (CaptureShape)shapePicker.SelectedIndex;
    public Rectangle Selection { get; private set; }
    public CaptureMode DestinationMode { get; private set; }
    public Point[] Polygon => points.Select(p => new Point(p.X - Selection.X, p.Y - Selection.Y)).ToArray();
    internal Rectangle PickerBounds => shapePicker.Bounds;
    private bool FixedSize => mode is not (CaptureMode.Color or CaptureMode.Scan) && preferences.ExactSize && Shape == CaptureShape.Rectangle;

    public SelectionOverlay(Bitmap desktop, Rectangle bounds, CaptureMode mode, CaptureShape shape = CaptureShape.Rectangle,
        AppSettings? preferences = null, Rectangle? rememberedSelection = null)
    {
        this.desktop = desktop;
        windows = DesktopWindows.List();
        this.mode = DestinationMode = mode;
        this.preferences = preferences ?? new AppSettings();
        Font = Theme.MakeFont();
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        DoubleBuffered = true;
        Cursor = Cursors.Cross;
        Text = mode switch { CaptureMode.Scan => "Snipping Tool+ — Scan a code", CaptureMode.Color => "Snipping Tool+ — Pick a color", CaptureMode.Text => "Snipping Tool+ — Extract text", CaptureMode.Copy => "Snipping Tool+ — Copy snip", _ => "Snipping Tool+ — Save snip" };
        AccessibleName = Text;
        Rectangle screen = Screen.FromPoint(Cursor.Position).Bounds;
        fullScreen = new Rectangle(screen.X - bounds.X, screen.Y - bounds.Y, screen.Width, screen.Height);
        shapePicker = new ShapePicker { Font = Theme.MakeFont() };
        shapePicker.Popup.Items[(int)CaptureShape.Scrolling].Enabled = mode is not (CaptureMode.Text or CaptureMode.Scan);
        shapePicker.Popup.Items[(int)CaptureShape.ScrollSection].Enabled = mode is not (CaptureMode.Text or CaptureMode.Scan);
        if (mode == CaptureMode.Scan) shape = CaptureShape.Rectangle;
        shapePicker.SelectedIndex = (int)((shape is CaptureShape.Scrolling or CaptureShape.ScrollSection) && mode == CaptureMode.Text ? CaptureShape.Rectangle : shape);
        captureSections = new OverlayToolbarButton
        {
            Glyph = ToolbarGlyph.Check, AccessibleName = "Capture selected sections",
            Enabled = false, Visible = SelectingSections
        };
        LayoutToolbar();
        captureSections.Click += (_, _) => { if (!Selection.IsEmpty && SelectingSections) Complete(); };
        captureSections.MouseEnter += (_, _) => { hoveredSection = Rectangle.Empty; Invalidate(); };
        Controls.Add(captureSections);
        shapePicker.SelectedIndexChanged += (_, _) =>
        {
            points.Clear(); Selection = Rectangle.Empty;
            ResetSections();
            LayoutToolbar();
            if (Shape == CaptureShape.FullScreen) { Selection = fullScreen; Complete(); }
            else { if (SelectsOnHover) SelectAt(pointer); Focus(); Invalidate(); }
        };
        shapePicker.Popup.Closed += (_, _) => Invalidate();
        if (rememberedSelection is Rectangle remembered && shape == CaptureShape.Rectangle &&
            new Rectangle(Point.Empty, desktop.Size).Contains(remembered)) Selection = remembered;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e); Activate();
        pointer = previousPointer = PointToClient(Cursor.Position);
        if (mode == CaptureMode.Color) return;
        if (Shape == CaptureShape.FullScreen) { Selection = fullScreen; DestinationMode = mode; DialogResult = DialogResult.OK; return; }
        if (SelectsOnHover) SelectAt(pointer);
        if (FixedSize)
        {
            if (preferences.CaptureWidth > desktop.Width || preferences.CaptureHeight > desktop.Height)
            {
                MessageBox.Show(this, "The exact capture size is larger than the desktop. Choose a smaller size in settings.", "Snipping Tool+");
                DialogResult = DialogResult.Cancel; return;
            }
            Selection = PlaceFixed(pointer);
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (mode == CaptureMode.Color)
        {
            var pixels = new Rectangle(Point.Empty, desktop.Size);
            e.Graphics.DrawImage(desktop, pixels, pixels, GraphicsUnit.Pixel);
            if (pixels.Contains(pointer) && !ModeToolbarBounds.Contains(pointer) && !shapePicker.Bounds.Contains(pointer))
            {
                Rectangle monitor = RectangleToClient(Screen.FromPoint(PointToScreen(pointer)).Bounds);
                ColorPicker.DrawCard(e.Graphics, desktop, pointer, monitor, format, lensRadius, Font, colorNameFont, DeviceDpi / 96f);
            }
        }
        else
        {
            DrawSelection(e.Graphics);
            if (mode == CaptureMode.Scan && !dragging && Shape == CaptureShape.Rectangle)
                DrawPill(e.Graphics, "Drag around one QR code or barcode", ModeToolbarBounds.Left, ModeToolbarBounds.Bottom + S(10));
            else if (!dragging && Shape == CaptureShape.Scrolling)
                DrawPill(e.Graphics, "Drag around the content that scrolls", ModeToolbarBounds.Left, ModeToolbarBounds.Bottom + S(10));
            else if (Shape == CaptureShape.ScrollSection)
                DrawPill(e.Graphics, "Click the pane you want to scroll", ModeToolbarBounds.Left, ModeToolbarBounds.Bottom + S(10));
            else if (Shape == CaptureShape.Section)
                DrawPill(e.Graphics, selectedSections.Count == 0 ? "Click sections to select" :
                    $"Press Enter to capture {selectedSections.Count} {(selectedSections.Count == 1 ? "section" : "sections")}", ModeToolbarBounds.Left, ModeToolbarBounds.Bottom + S(10));
        }
        DrawToolbar(e.Graphics);
    }

    private void DrawSelection(Graphics graphics)
    {
        graphics.DrawImageUnscaled(desktop, Point.Empty);
        using var shade = new SolidBrush(Color.FromArgb(PickingPane ? 192 : 112, Color.Black));
        graphics.FillRectangle(shade, ClientRectangle);
        if (PickingPane)
        {
            DrawSectionPreview(graphics);
            return;
        }
        if (Selection.Width > 0 && Selection.Height > 0)
        {
            if (Shape == CaptureShape.Freeform && points.Count >= 3)
            {
                using var path = new GraphicsPath(); path.AddPolygon(points.ToArray());
                var state = graphics.Save(); graphics.SetClip(path);
                graphics.DrawImageUnscaled(desktop, Point.Empty); graphics.Restore(state);
                using var contrast = new Pen(Color.Black, 3);
                using var line = new Pen(Color.White, 1);
                graphics.DrawPath(contrast, path);
                graphics.DrawPath(line, path);
            }
            else graphics.DrawImage(desktop, Selection, Selection, GraphicsUnit.Pixel);
            if (Shape != CaptureShape.Freeform)
            {
                using var contrast = new Pen(Color.Black, 3);
                using var outline = new Pen(Color.White, 1);
                var edge = new Rectangle(Selection.X, Selection.Y, Selection.Width - 1, Selection.Height - 1);
                graphics.DrawRectangle(contrast, edge);
                graphics.DrawRectangle(outline, edge);
            }
            DrawPill(graphics, $"{Selection.Width} × {Selection.Height}", Selection.Left,
                Selection.Top > 42 ? Selection.Top - 37 : Selection.Bottom + 10);
        }
        else
        {
            using var cross = new Pen(Color.FromArgb(110, Color.White));
            graphics.DrawLine(cross, pointer.X - 14, pointer.Y, pointer.X + 14, pointer.Y);
            graphics.DrawLine(cross, pointer.X, pointer.Y - 14, pointer.X, pointer.Y + 14);
        }
    }

    private void DrawSectionPreview(Graphics graphics)
    {
        foreach (var pane in selectedSections)
            graphics.DrawImage(desktop, pane, pane, GraphicsUnit.Pixel);

        if (!hoveredSection.IsEmpty && !selectedSections.Contains(hoveredSection))
        {
            graphics.DrawImage(desktop, hoveredSection, hoveredSection, GraphicsUnit.Pixel);
            using var dim = new SolidBrush(Color.FromArgb(102, Color.Black));
            graphics.FillRectangle(dim, hoveredSection);
        }

        if (!Selection.IsEmpty)
        {
            using var outline = new Pen(Color.FromArgb(190, Color.White));
            graphics.DrawRectangle(outline, Selection.Left, Selection.Top, Selection.Width - 1, Selection.Height - 1);
        }
    }

    private void ResetSections()
    {
        selectedSections.Clear();
        hoveredSection = Rectangle.Empty;
        captureSections.Enabled = false;
        captureSections.Visible = SelectingSections;
    }

    private void ToggleSection(Point location)
    {
        SelectAt(location);
        if (hoveredSection.IsEmpty) return;
        if (!selectedSections.Remove(hoveredSection)) selectedSections.Add(hoveredSection);
        Selection = selectedSections.Count == 0 ? Rectangle.Empty : selectedSections.Aggregate(Rectangle.Union);
        captureSections.Enabled = !Selection.IsEmpty;
        Invalidate();
    }

    private void DrawToolbar(Graphics graphics)
    {
        Rectangle toolbar = ModeToolbarBounds;
        toolbar.Size -= new Size(1, 1);
        CaptureChrome.DrawSurface(graphics, toolbar, Math.Max(1, (int)(10 * DeviceDpi / 96f)), Theme.Surface, Theme.Border);
        int activeMode = (int)EffectiveMode();
        for (int index = 0; index < Commands.Length; index++)
        {
            var button = ModeButtonBounds(index);
            if (activeMode == index || button.Contains(pointer))
                CaptureChrome.DrawSurface(graphics, button, Math.Max(1, (int)(7 * DeviceDpi / 96f)),
                    activeMode == index ? Theme.Ink : CaptureChrome.Hover);
            var command = Commands[index];
            ToolbarGlyphs.DrawLabel(graphics, command.Glyph, command.Label, Font, button,
                activeMode == index ? Theme.OnPrimary : Theme.Ink, DeviceDpi / 96f);
        }
        if (mode != CaptureMode.Color)
        {
            shapePicker.PaintOn(graphics, shapePicker.Location, shapePicker.Bounds.Contains(pointer));
            return;
        }
        var frame = new Rectangle(shapePicker.Location, shapePicker.Size - new Size(1, 1));
        CaptureChrome.DrawSurface(graphics, frame, S(10), Theme.Surface, Theme.Border);
        foreach (var option in Enum.GetValues<ColorFormat>())
        {
            Rectangle button = FormatBounds(option);
            bool selected = format == option;
            if (selected || button.Contains(pointer))
                CaptureChrome.DrawSurface(graphics, button, S(7), selected ? Theme.Ink : CaptureChrome.Hover);
            TextRenderer.DrawText(graphics, option.ToString(), Font, button, selected ? Theme.OnPrimary : Theme.Ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private Rectangle FormatBounds(ColorFormat option)
    {
        var inner = Rectangle.Inflate(shapePicker.Bounds, -S(4), -S(4));
        int index = (int)option;
        return Rectangle.FromLTRB(inner.X + inner.Width * index / 3, inner.Top,
            inner.X + inner.Width * (index + 1) / 3, inner.Bottom);
    }


    internal Rectangle ModeToolbarBounds
    {
        get
        {
            int width = S(8 + Commands.Sum(command => command.Width));
            int groupWidth = width + S(GroupGap) + S(PickerWidth);
            if (SelectingSections) groupWidth += S(GroupGap) + S(44);
            return new Rectangle(fullScreen.X + (fullScreen.Width - groupWidth) / 2,
                fullScreen.Y + S(20), width, S(44));
        }
    }
    private void LayoutToolbar()
    {
        var bar = ModeToolbarBounds;
        shapePicker.Bounds = new Rectangle(bar.Right + S(GroupGap), bar.Top, S(PickerWidth), bar.Height);
        captureSections.Bounds = new Rectangle(shapePicker.Right + S(GroupGap), bar.Top, bar.Height, bar.Height);
    }

    internal Rectangle ModeButtonBounds(int index)
    {
        Rectangle bar = ModeToolbarBounds;
        int offset = 4;
        for (int i = 0; i < index; i++) offset += Commands[i].Width;
        return Rectangle.FromLTRB(bar.Left + S(offset), bar.Top + S(4),
            bar.Left + S(offset + Commands[index].Width), bar.Bottom - S(4));
    }
    private void SetMode(CaptureMode value)
    {
        mode = DestinationMode = value;
        shapePicker.Popup.Items[(int)CaptureShape.Scrolling].Enabled = value is not (CaptureMode.Text or CaptureMode.Scan);
        shapePicker.Popup.Items[(int)CaptureShape.ScrollSection].Enabled = value is not (CaptureMode.Text or CaptureMode.Scan);
        if (value == CaptureMode.Scan || value == CaptureMode.Text && (Shape is CaptureShape.Scrolling or CaptureShape.ScrollSection)) shapePicker.SelectedIndex = (int)CaptureShape.Rectangle;
        LayoutToolbar();
        if (SelectsOnHover) SelectAt(pointer);
        captureSections.Visible = SelectingSections;
        if (value == CaptureMode.Color)
        {
            Selection = Rectangle.Empty;
            ResetSections();
        }
        else if (FixedSize && (preferences.CaptureWidth > desktop.Width || preferences.CaptureHeight > desktop.Height))
        {
            MessageBox.Show(this, "The exact capture size is larger than the desktop. Choose a smaller size in settings.", "Snipping Tool+");
            DialogResult = DialogResult.Cancel; return;
        }
        else if (Shape == CaptureShape.FullScreen) { Selection = fullScreen; Complete(); return; }
        Text = value switch
        {
            CaptureMode.Color => "Snipping Tool+ — Pick a color",
            CaptureMode.Text => "Snipping Tool+ — Extract text",
            CaptureMode.Scan => "Snipping Tool+ — Scan a code",
            CaptureMode.Save => "Snipping Tool+ — Save snip",
            _ => "Snipping Tool+ — Copy snip"
        };
        AccessibleName = Text;
        Invalidate();
    }

    private void DrawPill(Graphics graphics, string text, int x, int y)
    {
        Size measured = TextRenderer.MeasureText(text, Font);
        var rectangle = new Rectangle(Math.Clamp(x, 0, Math.Max(0, Width - measured.Width - 28)),
            Math.Clamp(y, 0, Math.Max(0, Height - measured.Height - 18)), measured.Width + 28, measured.Height + 18);
        CaptureChrome.DrawSurface(graphics, rectangle, 9, Color.FromArgb(245, CaptureChrome.Background));
        TextRenderer.DrawText(graphics, text, Font, rectangle, CaptureChrome.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private Rectangle PlaceFixed(Point position) => SelectionGeometry.Move(
        new Rectangle(position.X, position.Y, preferences.CaptureWidth, preferences.CaptureHeight), 0, 0, desktop.Size);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Right) { DialogResult = DialogResult.Cancel; return; }
        if (e.Button != MouseButtons.Left) return;
        if (ModeToolbarBounds.Contains(e.Location))
        {
            for (int index = 0; index < Commands.Length; index++)
                if (ModeButtonBounds(index).Contains(e.Location)) { SetMode((CaptureMode)index); break; }
            return;
        }
        if (shapePicker.Bounds.Contains(e.Location))
        {
            if (mode == CaptureMode.Color)
            {
                foreach (var option in Enum.GetValues<ColorFormat>())
                    if (FormatBounds(option).Contains(e.Location)) format = option;
                Invalidate(); return;
            }
            shapePicker.OpenMenuAt(this, new Point(shapePicker.Left, shapePicker.Bottom + 6)); Invalidate(); return;
        }
        if (mode == CaptureMode.Color) { Pick(e.Location); return; }
        if (Shape == CaptureShape.ScrollSection)
        {
            ConfirmScrollPane(e.Location);
            return;
        }
        if (SelectingSections)
        {
            if (!captureSections.Bounds.Contains(e.Location)) ToggleSection(e.Location);
            return;
        }
        if (Shape == CaptureShape.Window)
        {
            SelectAt(e.Location);
            if (!Selection.IsEmpty) Complete();
            return;
        }
        if (FixedSize) { if (!keyboardPlacement) Selection = PlaceFixed(e.Location); Complete(); return; }
        anchor = previousPointer = e.Location;
        points.Clear(); points.Add(e.Location);
        Selection = Rectangle.Empty;
        dragging = true; Capture = true;
    }

    private void ConfirmScrollPane(Point local)
    {
        SelectAt(local);
        if (hoveredSection.IsEmpty) return;
        ScrollPoint = PointToScreen(local);
        Selection = hoveredSection;
        Complete();
    }

    private void SelectAt(Point local)
    {
        if (PickingPane)
        {
            if (ModeToolbarBounds.Contains(local) || shapePicker.Bounds.Contains(local) || (SelectingSections && captureSections.Bounds.Contains(local)))
            {
                hoveredSection = Rectangle.Empty;
                return;
            }
            var screenPoint = PointToScreen(local);
            var area = Screen.FromPoint(screenPoint).Bounds;
            if (Shape == CaptureShape.ScrollSection)
            {
                var source = windows.FirstOrDefault(item => item.Bounds.Contains(screenPoint));
                if (source != null)
                {
                    var client = DesktopWindows.ClientBounds(source);
                    area.Intersect(client.Contains(screenPoint) ? client : source.Bounds);
                }
            }
            area = Rectangle.Intersect(RectangleToClient(area), new Rectangle(Point.Empty, desktop.Size));
            if (!sections.TryGetValue(area, out var regions))
                sections[area] = regions = SectionDetector.Find(desktop, area);
            hoveredSection = regions.Find(section => section.Contains(local));
            return;
        }
        var window = windows.FirstOrDefault(item => item.Bounds.Contains(PointToScreen(local)));
        SelectedWindow = window?.Handle ?? 0;
        Selection = window == null ? Rectangle.Empty : RectangleToClient(window.Bounds);
    }

    private void Pick(Point location)
    {
        if (!new Rectangle(Point.Empty, desktop.Size).Contains(location)) return;
        PickedValue = ColorPicker.Value(desktop.GetPixel(location.X, location.Y), format);
        DialogResult = DialogResult.OK;
    }

    private void Zoom(int direction)
    {
        lensRadius = Math.Clamp(lensRadius - Math.Sign(direction), 1, 7);
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (mode == CaptureMode.Color) Zoom(e.Delta);
        base.OnMouseWheel(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        pointer = e.Location;
        if (mode != CaptureMode.Color && SelectsOnHover) SelectAt(pointer);
        else if (dragging && spaceDown)
            MoveSelection(pointer.X - previousPointer.X, pointer.Y - previousPointer.Y);
        else if (dragging)
        {
            points.Add(new Point(Math.Clamp(pointer.X, 0, desktop.Width - 1), Math.Clamp(pointer.Y, 0, desktop.Height - 1)));
            Selection = Shape == CaptureShape.Freeform ? PolygonBounds() : CaptureService.SelectionBetween(anchor, pointer, desktop.Size);
        }
        else if (FixedSize && pointer != previousPointer && !shapePicker.Bounds.Contains(pointer))
        { keyboardPlacement = false; Selection = PlaceFixed(pointer); }
        previousPointer = pointer; Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!dragging || e.Button != MouseButtons.Left) return;
        dragging = false; Capture = false;
        if (!spaceDown && e.Location != pointer) Selection = Shape == CaptureShape.Freeform ? PolygonBounds() : CaptureService.SelectionBetween(anchor, e.Location, desktop.Size);
        if (Shape == CaptureShape.Freeform && points.Count < 3) { Selection = Rectangle.Empty; Invalidate(); return; }
        if (Selection.Width > 1 && Selection.Height > 1) Complete();
        else { Selection = Rectangle.Empty; Invalidate(); }
    }

    internal void MoveSelection(int dx, int dy)
    {
        Rectangle moved = SelectionGeometry.Move(Selection, dx, dy, desktop.Size);
        int actualX = moved.X - Selection.X, actualY = moved.Y - Selection.Y;
        Selection = moved;
        anchor.Offset(actualX, actualY);
        for (int i = 0; i < points.Count; i++) points[i] = new Point(points[i].X + actualX, points[i].Y + actualY);
    }

    protected override bool IsInputKey(Keys keyData) =>
        (mode == CaptureMode.Color && (keyData & Keys.KeyCode) == Keys.Tab) || (keyData & Keys.KeyCode) is
        Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Space or Keys.Enter || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; e.Handled = true; }
        else if (mode == CaptureMode.Color)
        {
            if (e.KeyCode == Keys.Enter) Pick(pointer);
            else if (e.Control && e.KeyCode is Keys.Add or Keys.Oemplus) Zoom(1);
            else if (e.Control && e.KeyCode is Keys.Subtract or Keys.OemMinus) Zoom(-1);
            else if (e.KeyCode == Keys.Tab) format = (ColorFormat)(((int)format + (e.Shift ? 2 : 1)) % 3);
            else if (e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
            {
                int x = Math.Clamp(pointer.X + (e.KeyCode == Keys.Right ? 1 : e.KeyCode == Keys.Left ? -1 : 0), 0, desktop.Width - 1);
                int y = Math.Clamp(pointer.Y + (e.KeyCode == Keys.Down ? 1 : e.KeyCode == Keys.Up ? -1 : 0), 0, desktop.Height - 1);
                pointer = new Point(x, y);
                Cursor.Position = PointToScreen(pointer);
            }
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Space) { spaceDown = true; e.Handled = true; }
        else if (e.KeyCode == Keys.Enter && Shape == CaptureShape.ScrollSection) { ConfirmScrollPane(pointer); e.Handled = true; }
        else if (e.KeyCode == Keys.Enter && Selection.Width > 1 && Selection.Height > 1) { Complete(); e.Handled = true; }
        else if (e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down && Selection.Width > 0)
        {
            if (SelectsOnHover) return;
            int step = e.Shift ? 10 : 1;
            MoveSelection(e.KeyCode == Keys.Left ? -step : e.KeyCode == Keys.Right ? step : 0,
                e.KeyCode == Keys.Up ? -step : e.KeyCode == Keys.Down ? step : 0);
            keyboardPlacement = true; e.Handled = true;
        }
        Invalidate(); base.OnKeyDown(e);
    }
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space) spaceDown = false;
        Invalidate(); base.OnKeyUp(e);
    }
    internal static CaptureMode ResolveMode(CaptureMode requested, bool alt) => requested is CaptureMode.Text or CaptureMode.Color or CaptureMode.Scan ? requested : alt ?
        (requested == CaptureMode.Copy ? CaptureMode.Save : CaptureMode.Copy) : requested;
    private CaptureMode EffectiveMode() => ResolveMode(mode, ModifierKeys.HasFlag(Keys.Alt));
    private void Complete() { DestinationMode = EffectiveMode(); DialogResult = DialogResult.OK; }
    private Rectangle PolygonBounds() => points.Count == 0 ? Rectangle.Empty :
        Rectangle.Intersect(new Rectangle(Point.Empty, desktop.Size), Rectangle.FromLTRB(
            points.Min(p => p.X), points.Min(p => p.Y), points.Max(p => p.X) + 1, points.Max(p => p.Y) + 1));
    public Bitmap CreateImage() => Shape == CaptureShape.Freeform
        ? CaptureService.CropFreeform(desktop, points.ToArray(), Selection) : CaptureService.Crop(desktop, Selection);
    protected override void WndProc(ref Message message)
    {
        if (message.Msg is 0x001a or 0x031a) { Theme.Refresh(); Invalidate(); }
        base.WndProc(ref message);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { shapePicker.Dispose(); colorNameFont.Dispose(); }
        base.Dispose(disposing);
    }
}
