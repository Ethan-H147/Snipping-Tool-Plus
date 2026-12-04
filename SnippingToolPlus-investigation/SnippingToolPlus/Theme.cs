using System.Drawing.Drawing2D;
using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace SnippingToolPlus;

internal static class Theme
{
    public static bool Dark { get; private set; } = ReadDark();
    internal static bool? TestDark { get; set; }
    public static bool IsDark => TestDark ?? Dark;
    public const string FontFamily = "Segoe UI Variable Text";
    internal static Color Gray(int level) => Color.FromArgb(level, level, level);
    public static Color Background => IsDark ? Gray(25) : Gray(249);
    public static Color Surface => IsDark ? Gray(36) : Color.White;
    public static Color Field => IsDark ? Gray(43) : Gray(238);
    public static Color Ink => IsDark ? Gray(246) : Gray(24);
    public static Color Muted => IsDark ? Gray(184) : Gray(90);
    public static Color Accent => Ink;
    public static Color OnPrimary => IsDark ? Gray(20) : Color.White;
    public static Color Border => IsDark ? Gray(72) : Gray(210);
    public static Font MakeFont(float size = 10, bool bold = false) => new(
        bold ? "Segoe UI Variable Text Semibold" : FontFamily, size, FontStyle.Regular);
    private static bool ReadDark()
    {
        try { using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0; }
        catch { return false; }
    }
    public static void Refresh() => Dark = ReadDark();
    public static void Apply(Control control)
    {
        control.ForeColor = control.Tag as string == "muted" ? Muted : Ink;
        control.BackColor = control switch
        {
            HotkeyBox => Field, TextBox or NumericUpDown => Surface,
            _ => Background
        };
        if (control is ShapePicker) control.BackColor = Color.Transparent;
        if (control is FieldFrame) control.BackColor = Background;
        else if (control is TextBox && control.Parent?.Tag as string == "field") control.BackColor = Field;
        if (control.Tag as string is "divider") control.BackColor = Border;
        foreach (Control child in control.Controls) Apply(child);
        if (control is Form form && form.IsHandleCreated)
        {
            int dark = IsDark ? 1 : 0;
            _ = DwmSetWindowAttribute(form.Handle, 20, ref dark, 4);
        }
        control.Invalidate(true);
    }
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    public static GraphicsPath RoundedRectangle(Rectangle rectangle, int radius)
    {
        var path = new GraphicsPath();
        int diameter = radius * 2;
        path.AddArc(rectangle.Left, rectangle.Top, diameter, diameter, 180, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Top, diameter, diameter, 270, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rectangle.Left, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}

internal sealed class FieldFrame : Panel
{
    public FieldFrame() { DoubleBuffered = true; BackColor = Theme.Background; }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (Controls.Count == 1 && Controls[0] is HotkeyBox shortcut)
            shortcut.Top = (ClientSize.Height - shortcut.Height) / 2;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        CaptureChrome.DrawSurface(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1),
            Math.Max(1, (int)(6 * DeviceDpi / 96f)), Tag as string == "field" ? Theme.Field : Theme.Surface, Theme.Border);
    }
}

internal static class CaptureChrome
{
    internal static Color Gray(int level) => Color.FromArgb(level, level, level);
    public static Color Background => Theme.Surface;
    public static Color Hover => Theme.IsDark ? Theme.Gray(56) : Theme.Gray(232);
    public static Color Selected => Theme.IsDark ? Theme.Gray(66) : Theme.Gray(224);
    public static Color Border => Theme.Border;
    public static Color Text => Theme.Ink;
    public static Color Muted => Theme.Muted;
    public static Color Focus => Theme.Accent;

    public static void DrawSurface(Graphics graphics, Rectangle bounds, int radius, Color? fill = null, Color? border = null)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Theme.RoundedRectangle(bounds, radius);
        using var brush = new SolidBrush(fill ?? Background);
        graphics.FillPath(brush, path);
        if (border is Color line)
        {
            using var pen = new Pen(line);
            graphics.DrawPath(pen, path);
        }
    }
}

internal sealed class Card : Panel
{
    public Card()
    {
        DoubleBuffered = true;
        BackColor = Theme.Background;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Theme.RoundedRectangle(new Rectangle(0, 0, Width - 1, Height - 1), 12);
        using var brush = new SolidBrush(Theme.Surface);
        using var pen = new Pen(Theme.Border);
        e.Graphics.FillPath(brush, path);
        e.Graphics.DrawPath(pen, path);
    }
}

internal sealed class ActionButton : Button
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Primary { get; init; }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal ToolbarGlyph Glyph { get; init; }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Selected { get; set; }

    public ActionButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        bool hover = ClientRectangle.Contains(PointToClient(Cursor.Position));
        bool navigation = Tag as string == "navigation";
        Color background = navigation ? (hover ? CaptureChrome.Hover : BackColor)
            : Primary ? (hover ? (Theme.IsDark ? Theme.Gray(215) : Theme.Gray(55)) : Theme.Ink)
            : (Selected ? CaptureChrome.Selected : hover ? CaptureChrome.Hover : Theme.Surface);
        if (!Enabled) background = Theme.Field;
        using var path = Theme.RoundedRectangle(new Rectangle(0, 0, Width - 1, Height - 1), 8);
        using var brush = new SolidBrush(background);
        e.Graphics.FillPath(brush, path);
        if (!Primary && !navigation)
        {
            using var border = new Pen(Theme.Border);
            e.Graphics.DrawPath(border, path);
        }
        Color ink = !Enabled ? Theme.Muted : Primary ? Theme.OnPrimary : navigation && !Selected ? Theme.Muted : Theme.Ink;
        if (Glyph != ToolbarGlyph.None)
            ToolbarGlyphs.DrawLabel(e.Graphics, Glyph, Text, Font, ClientRectangle, ink, DeviceDpi / 96f);
        else
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        if (navigation && Selected)
        {
            int inset = (int)(12 * DeviceDpi / 96f);
            using var indicator = new SolidBrush(Theme.Ink);
            e.Graphics.FillRectangle(indicator, inset, Height - 3, Width - 2 * inset, 3);
        }
        if (Focused && ShowFocusCues)
        {
            using var focusPen = new Pen(Primary ? Theme.OnPrimary : Theme.Accent, 2);
            using var focusPath = Theme.RoundedRectangle(Rectangle.Inflate(ClientRectangle, -4, -4), 5);
            e.Graphics.DrawPath(focusPen, focusPath);
        }
    }
}

internal sealed class MonochromeCheckBox : CheckBox
{
    private int S(float units) => (int)Math.Round(units * DeviceDpi / 96f);
    private const TextFormatFlags LabelFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding |
        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;

    public override Size GetPreferredSize(Size proposedSize)
    {
        Size label = TextRenderer.MeasureText(Text, Font, Size.Empty, LabelFlags);
        return new Size(S(25) + label.Width + S(3), Math.Max(S(23), label.Height + S(2)));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        int side = S(15);
        var box = new Rectangle(S(1), (Height - side) / 2, side, side);
        Color ink = Enabled ? Theme.Ink : Theme.Muted;
        CaptureChrome.DrawSurface(e.Graphics, box, S(3), Checked ? ink : Theme.Surface,
            Checked ? ink : Theme.Muted);
        if (Checked)
        {
            using var stroke = new Pen(Theme.OnPrimary, S(1.5f)) { StartCap = LineCap.Round,
                EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            e.Graphics.DrawLines(stroke, [new Point(box.Left + S(3), box.Top + S(8)),
                new Point(box.Left + S(6), box.Top + S(11)), new Point(box.Left + S(12), box.Top + S(4))]);
        }
        var label = Rectangle.FromLTRB(S(24), 0, Width, Height);
        TextRenderer.DrawText(e.Graphics, Text, Font, label, ink, LabelFlags);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle, ink, BackColor);
    }
}

internal sealed class HotkeyBox : TextBox
{
    public Hotkey Value { get; private set; }
    public event Action? ValueChanged;

    public HotkeyBox(Hotkey hotkey)
    {
        Value = hotkey;
        Text = hotkey.ToString();
        ReadOnly = true;
        BorderStyle = BorderStyle.None;
        BackColor = Theme.Field;
        ForeColor = Theme.Accent;
        TextAlign = HorizontalAlignment.Center;
        Font = Theme.MakeFont(9, true);
        Cursor = Cursors.Hand;
        ShortcutsEnabled = false;
    }

    public void SetHotkey(Hotkey hotkey)
    {
        Value = hotkey;
        Text = hotkey.ToString();
        Select(0, 0);
        ValueChanged?.Invoke();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        Keys key = keyData & Keys.KeyCode;
        if (key is Keys.Tab or Keys.Escape) return base.ProcessCmdKey(ref msg, keyData);
        HotkeyModifiers modifiers = HotkeyModifiers.None;
        if (keyData.HasFlag(Keys.Control)) modifiers |= HotkeyModifiers.Control;
        if (keyData.HasFlag(Keys.Alt)) modifiers |= HotkeyModifiers.Alt;
        if (keyData.HasFlag(Keys.Shift)) modifiers |= HotkeyModifiers.Shift;
        var value = new Hotkey(key, modifiers);
        if (value.IsValid)
        {
            SetHotkey(value);
        }
        return true;
    }
}

