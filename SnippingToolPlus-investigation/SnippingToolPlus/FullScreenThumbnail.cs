using System.Diagnostics;

namespace SnippingToolPlus;

internal sealed class FullScreenThumbnail : Form
{
    private readonly Bitmap thumbnail;
    private readonly Point entrance;
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 15 };
    private readonly Stopwatch elapsed = new();
    private readonly Rectangle restingBounds;
    private const int SlideMilliseconds = 180;
    private const int HoldMilliseconds = 2000;
    internal event Action? CropRequested;

    internal FullScreenThumbnail(Bitmap capture, Rectangle workArea)
    {
        AccessibleName = "Fullscreen snip. Click to crop or annotate.";
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        BackColor = Theme.Border;
        // Start on the captured monitor so DeviceDpi reflects that screen.
        Bounds = new Rectangle(workArea.Right - 2, workArea.Bottom - 2, 1, 1);
        _ = Handle;
        float scale = DeviceDpi / 96f;
        double fit = Math.Min(Math.Min(224 * scale, workArea.Width * .32) / capture.Width,
            Math.Min(150 * scale, workArea.Height * .32) / capture.Height);
        var size = new Size(Math.Max(1, (int)Math.Round(capture.Width * fit)),
            Math.Max(1, (int)Math.Round(capture.Height * fit)));
        thumbnail = new Bitmap(capture, size);
        int margin = (int)Math.Round(16 * scale);
        int frame = Math.Max(1, (int)Math.Round(2 * scale));
        var card = new Size(size.Width + frame * 2, size.Height + frame * 2);
        restingBounds = new Rectangle(workArea.Right - card.Width - margin, workArea.Bottom - card.Height - margin, card.Width, card.Height);
        entrance = new Point(workArea.Right - card.Width, workArea.Bottom - card.Height);
        Bounds = new Rectangle(entrance, card);
        timer.Tick += (_, _) => Animate();
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; }
    }

    protected override void WndProc(ref Message message)
    {
        const int mouseActivate = 0x21, windowPosChanging = 0x46;
        if (message.Msg == mouseActivate) { message.Result = 3; return; } // MA_NOACTIVATE
        if (message.Msg == windowPosChanging)
        {
            // Preserve the foreground window during the initial show as well as moves.
            int offset = IntPtr.Size * 2 + sizeof(int) * 4;
            int flags = System.Runtime.InteropServices.Marshal.ReadInt32(message.LParam, offset);
            System.Runtime.InteropServices.Marshal.WriteInt32(message.LParam, offset, flags | 0x10);
        }
        base.WndProc(ref message);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        elapsed.Restart();
        Animate();
        timer.Start();
    }

    private void Animate()
    {
        if (elapsed.ElapsedMilliseconds >= SlideMilliseconds + HoldMilliseconds) { Close(); return; }
        double progress = Math.Min(1, elapsed.Elapsed.TotalMilliseconds / SlideMilliseconds);
        double remaining = Math.Pow(1 - progress, 3);
        int x = restingBounds.X + (int)Math.Round((entrance.X - restingBounds.X) * remaining);
        int y = restingBounds.Y + (int)Math.Round((entrance.Y - restingBounds.Y) * remaining);
        Location = new Point(x, y);
        if (progress >= 1) timer.Interval = Math.Max(1, (int)(SlideMilliseconds + HoldMilliseconds - elapsed.ElapsedMilliseconds));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        e.Graphics.DrawImageUnscaled(thumbnail, (Width - thumbnail.Width) / 2, (Height - thumbnail.Height) / 2);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left) CropRequested?.Invoke();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { timer.Dispose(); thumbnail.Dispose(); }
        base.Dispose(disposing);
    }
}
