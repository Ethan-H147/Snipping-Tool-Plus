using System.Runtime.InteropServices;

namespace SnippingToolPlus;

internal static class ScrollingCapture
{
    private sealed class ScrollProgressWindow : Form
    {
        protected override bool ShowWithoutActivation => true;
    }

    [DllImport("user32.dll")] private static extern bool SetWindowDisplayAffinity(nint hwnd, uint affinity);

    internal static async Task<Bitmap?> RunAsync(Rectangle region, Point? scrollPoint = null,
        Func<string, bool>? confirmPartial = null)
    {
        if (region.Width < 48 || region.Height < 96)
            throw new InvalidOperationException("Select a scrolling area at least 48 pixels wide and 96 pixels tall.");
        if ((long)region.Width * region.Height > 24000000)
            throw new InvalidOperationException("Select a smaller scrolling area.");

        var targetPoint = scrollPoint ?? new Point(region.Left + region.Width / 2, region.Top + region.Height / 2);
        if (!region.Contains(targetPoint)) throw new ArgumentOutOfRangeException(nameof(scrollPoint));
        await Task.Delay(180);
        nint target = DesktopWindows.WindowFromPoint(targetPoint);
        nint root = DesktopWindows.GetAncestor(target, 2);
        if (target == 0 || root == 0) throw new InvalidOperationException("Select the content of a scrollable window.");

        using var bar = new ScrollProgressWindow
        {
            Text = "Scrolling capture", FormBorderStyle = FormBorderStyle.FixedToolWindow, ControlBox = false,
            StartPosition = FormStartPosition.Manual, TopMost = true, ShowInTaskbar = false,
            AutoScaleMode = AutoScaleMode.Dpi, Font = SystemFonts.MessageBoxFont, BackColor = Theme.Surface,
            ForeColor = Theme.Ink, ClientSize = new Size(324, 45)
        };
        var status = new Label { Text = "Starting…", AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Bounds = new(10, 4, 146, 36) };
        var finish = new Button { Text = "Finish", Bounds = new(160, 7, 72, 30), Enabled = false };
        var cancel = new Button { Text = "Cancel", Bounds = new(238, 7, 76, 30) };
        bar.Controls.AddRange([status, finish, cancel]);
        bar.AcceptButton = finish;
        bar.CancelButton = cancel;
        bool finished = false, cancelled = false;
        finish.Click += (_, _) => finished = true;
        cancel.Click += (_, _) => cancelled = true;
        bar.FormClosing += (_, _) => cancelled = true;
        var screen = Screen.FromPoint(targetPoint).WorkingArea;
        var positions = new[] { new Point(region.Left, region.Top - bar.Height - 4), new Point(region.Left, region.Bottom + 4),
            new Point(region.Right + 4, region.Top), new Point(region.Left - bar.Width - 4, region.Top) };
        Point Clamp(Point pos) => new(Math.Clamp(pos.X, screen.Left, Math.Max(screen.Left, screen.Right - bar.Width)),
            Math.Clamp(pos.Y, screen.Top, Math.Max(screen.Top, screen.Bottom - bar.Height)));
        bar.Location = positions.Select(Clamp).FirstOrDefault(pos => !region.IntersectsWith(new Rectangle(pos, bar.Size)),
            positions.Select(Clamp).FirstOrDefault(pos => !new Rectangle(pos, bar.Size).Contains(targetPoint), Clamp(region.Location)));
        // A full viewport may leave no space outside it. Exclude the progress
        // window from capture in that case, including when it changes size for DPI.
        bar.Show();
        if (!SetWindowDisplayAffinity(bar.Handle, 0x11) && bar.Bounds.IntersectsWith(region))
            throw new InvalidOperationException("Leave space above or below the selection for the capture controls.");
        await Task.Delay(160);
        if (cancelled) return null;
        bool SameTarget() => DesktopWindows.GetAncestor(DesktopWindows.WindowFromPoint(targetPoint), 2) == root;
        if (!SameTarget()) throw new InvalidOperationException("Select a region inside the scrolling content.");
        using var initial = await Task.Run(() => CaptureService.FreezeDesktop(region));
        using var stitch = new ScrollStitcher(initial);
        var originalBounds = DesktopWindows.List().FirstOrDefault(w => w.Handle == root)?.Bounds;
        int idle = 0;
        finish.Enabled = true;
        while (!finished && !cancelled)
        {
            status.Text = $"Scrolling ({stitch.Height:N0} px)";
            if (!SameTarget() || DesktopWindows.List().FirstOrDefault(w => w.Handle == root)?.Bounds != originalBounds)
            {
                cancelled = !KeepPartial("The scrolling window moved or was covered.");
                break;
            }
            var coords = (nint)((targetPoint.X & 0xffff) | (targetPoint.Y << 16));
            if (!NativeMethods.PostMessage(target, 0x020A, (nint)(-120 << 16), coords))
            {
                cancelled = !KeepPartial("Windows could not scroll this window.");
                break;
            }
            // Let wheel animation and deferred browser painting settle. Retry a
            // mismatched frame without sending another wheel event.
            int shift = -1;
            try
            {
                for (int sample = 0; sample < 3 && shift <= 0; sample++)
                {
                    await Task.Delay(sample == 0 ? 350 : 180);
                    if (cancelled || finished) break;
                    if (!SameTarget() || DesktopWindows.List().FirstOrDefault(w => w.Handle == root)?.Bounds != originalBounds)
                        throw new InvalidOperationException("The scrolling window moved or was covered.");
                    using var frame = await Task.Run(() => CaptureService.FreezeDesktop(region));
                    if (cancelled || finished) break;
                    shift = stitch.Append(frame);
                }
            }
            catch (InvalidOperationException error) { if (!cancelled) cancelled = !KeepPartial(error.Message); break; }
            if (cancelled || finished) break;
            if (shift < 0) { cancelled = !KeepPartial("The frames no longer overlap clearly. For best results, select only the content that scrolls."); break; }
            idle = shift == 0 ? idle + 1 : 0;
            if (idle == 2)
            {
                if (stitch.Height == initial.Height) cancelled = !KeepPartial("The selected area did not scroll.");
                break;
            }
        }
        return cancelled ? null : stitch.Render();

        bool KeepPartial(string reason)
        {
            string message = $"{reason}\n\nKeep the {stitch.Height:N0}-pixel capture so far?";
            return confirmPartial?.Invoke(message) ?? (MessageBox.Show(bar, message, "Scrolling capture",
                MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes);
        }
    }
}
