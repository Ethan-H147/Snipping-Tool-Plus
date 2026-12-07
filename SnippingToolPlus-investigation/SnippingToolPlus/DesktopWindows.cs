using System.Runtime.InteropServices;
using System.Text;

namespace SnippingToolPlus;

internal sealed record DesktopWindow(nint Handle, Rectangle Bounds);

internal static class DesktopWindows
{
    private delegate bool EnumProc(nint window, nint data);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc callback, nint data);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint window, int index);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint window, StringBuilder name, int length);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out RECT rect);
    [DllImport("user32.dll")] private static extern bool GetClientRect(nint window, out RECT rect);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint window, ref Point point);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] private static extern int Frame(nint window, int attribute, out RECT rect, int size);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] private static extern int Cloaked(nint window, int attribute, out int value, int size);
    [DllImport("user32.dll", EntryPoint = "SetForegroundWindow")] internal static extern bool Activate(nint window);
    [DllImport("user32.dll")] internal static extern nint WindowFromPoint(Point point);
    [DllImport("user32.dll")] internal static extern nint GetAncestor(nint window, uint flag);
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }

    internal static Rectangle ClientBounds(DesktopWindow window)
    {
        var origin = Point.Empty;
        if (!GetClientRect(window.Handle, out var rect) || !ClientToScreen(window.Handle, ref origin))
            return window.Bounds;
        return Rectangle.Intersect(window.Bounds, new Rectangle(origin, new Size(rect.Right, rect.Bottom)));
    }

    internal static List<DesktopWindow> List()
    {
        var windows = new List<DesktopWindow>();
        EnumWindows((window, _) =>
        {
            if (!IsWindowVisible(window) || IsIconic(window) || (Cloaked(window, 14, out int cloaked, 4) == 0 && cloaked != 0)) return true;
            int style = GetWindowLong(window, -20);
            // Skip click-through surfaces and non-activating utility overlays.
            if ((style & 0x20) != 0 || (style & 0x08000080) == 0x08000080) return true;
            var name = new StringBuilder(128);
            GetClassName(window, name, name.Capacity);
            if (name.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd") return true;
            if (Frame(window, 9, out var rect, 16) != 0 && !GetWindowRect(window, out rect)) return true;
            var visible = Rectangle.Intersect(SystemInformation.VirtualScreen, Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom));
            if (visible.Width > 1 && visible.Height > 1) windows.Add(new(window, visible));
            return true;
        }, 0);
        return windows;
    }

    internal static async Task<Rectangle> RevealAsync(nint window)
    {
        Activate(window);
        await Task.Delay(180);
        var windows = List();
        int index = windows.FindIndex(item => item.Handle == window);
        if (index < 0) throw new InvalidOperationException("The selected window closed or moved off screen.");
        var bounds = windows[index].Bounds;
        if (windows.Take(index).Any(other => other.Bounds.IntersectsWith(bounds)))
            throw new InvalidOperationException("Another window covers part of the selected window. Bring it fully into view and try again.");
        return bounds;
    }
}
