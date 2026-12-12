namespace SnippingToolPlus;

internal sealed partial class FullScreenCropEditor
{
    private readonly Panel toolbar = new();
    private readonly ActionButton pin = new() { Text = "Pin to screen", Glyph = ToolbarGlyph.Pin, AccessibleName = "Pin to screen" };
    internal bool PinRequested { get; private set; }
    private readonly List<OverlayToolbarButton> buttons = [];
    private readonly OverlayToolbarButton style = new() { AccessibleName = "Color and thickness" };
    private readonly OverlayToolbarButton undo = new() { Glyph = ToolbarGlyph.Undo, AccessibleName = "Undo" };
    private readonly OverlayToolbarButton redo = new() { Glyph = ToolbarGlyph.Redo, AccessibleName = "Redo" };
    private Color ink = Color.FromArgb(238, 54, 67);
    private Color highlight = Color.FromArgb(255, 214, 10);
    private Color Ink => tool == ToolbarGlyph.Highlight ? highlight : ink;
    private float thickness = 1;

    private void BuildToolbar()
    {
        Controls.Add(toolbar);
        Controls.Add(pin);
        tip.SetToolTip(pin, "Pin to screen");
        pin.Click += (_, _) =>
        {
            FinishText();
            PinRequested = true;
            DialogResult = DialogResult.OK;
        };
        void Add(OverlayToolbarButton button, string hint, Action click)
        {
            buttons.Add(button);
            toolbar.Controls.Add(button);
            tip.SetToolTip(button, hint);
            button.Click += (_, _) => { FinishText(); click(); };
        }
        foreach (var glyph in new[] { ToolbarGlyph.Crop, ToolbarGlyph.Pen, ToolbarGlyph.Arrow, ToolbarGlyph.Rectangle,
                     ToolbarGlyph.Highlight, ToolbarGlyph.Text, ToolbarGlyph.Blur })
        {
            var button = new OverlayToolbarButton { Glyph = glyph, AccessibleName = glyph.ToString() };
            var hint = glyph switch
            {
                ToolbarGlyph.Text => "Text\nClick to type and press Enter to place",
                ToolbarGlyph.Blur => "Blur\nDrag over an area",
                ToolbarGlyph.Crop => "Crop\nDrag an edge to resize",
                _ => glyph.ToString()
            };
            Add(button, hint, () => { tool = glyph; RefreshTools(); Invalidate(); });
        }
        Add(style, "Color and thickness", ShowStyleMenu);
        Add(undo, "Undo (Ctrl+Z)", () => Step(-1));
        Add(redo, "Redo (Ctrl+Y)", () => Step(1));
        RefreshTools();
    }

    private void LayoutToolbar()
    {
        int gap = S(10);
        bool compact = ClientSize.Width < S(610);
        pin.Text = compact ? "" : "Pin to screen";
        int pinWidth = S(compact ? 44 : 142);
        pin.Bounds = new Rectangle(confirm.Left - gap - pinWidth, confirm.Top, pinWidth, confirm.Height);
        int size = Math.Min(S(40), Math.Max(1, (pin.Left - S(24) - gap * 3) / buttons.Count));
        toolbar.Bounds = new Rectangle(S(16), confirm.Top, buttons.Count * size + gap * 3, confirm.Height);
        int left = 0;
        foreach (var button in buttons)
        {
            if (button.Glyph == ToolbarGlyph.Pen || button == style || button == undo) left += gap;
            button.Bounds = new Rectangle(left, 0, size, toolbar.Height);
            left += size;
        }
    }

    private void RefreshTools()
    {
        undo.Enabled = position > 0;
        redo.Enabled = position < history.Count;
        style.Tag = Ink;
        foreach (var button in buttons)
        {
            button.Selected = button.Glyph == tool;
            button.Invalidate();
        }
    }

    private void ShowStyleMenu()
    {
        var menu = new ContextMenuStrip { Renderer = new ThemeMenuRenderer(), BackColor = Theme.Surface };
        menu.Closed += (_, _) => menu.Dispose();
        foreach (var (name, color) in new[] { ("Red", Color.FromArgb(238, 54, 67)), ("Orange", Color.DarkOrange),
                     ("Yellow", Color.FromArgb(255, 214, 10)), ("Green", Color.MediumSeaGreen),
                     ("Blue", Color.DodgerBlue), ("Purple", Color.MediumPurple), ("Black", Color.Black), ("White", Color.White) })
        {
            var item = new ToolStripMenuItem(name) { Checked = color == Ink };
            item.ForeColor = Theme.Ink;
            item.Click += (_, _) =>
            {
                if (tool == ToolbarGlyph.Highlight) highlight = color;
                else ink = color;
                RefreshTools();
            };
            menu.Items.Add(item);
        }
        menu.Items.Add(new ToolStripSeparator());
        foreach (var (name, value) in new[] { ("Thin", .6f), ("Medium", 1f), ("Thick", 1.6f) })
        {
            var item = new ToolStripMenuItem(name) { Checked = thickness == value };
            item.Click += (_, _) => thickness = value;
            menu.Items.Add(item);
        }
        menu.Show(style, Point.Empty, ToolStripDropDownDirection.AboveRight);
    }
}
