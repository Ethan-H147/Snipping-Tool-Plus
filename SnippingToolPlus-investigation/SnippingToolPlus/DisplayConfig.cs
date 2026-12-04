using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SnippingToolPlus;

internal static class DisplayConfig
{
    internal static uint WhiteLevelFor(string monitor)
    {
        foreach (var path in ActivePaths())
        {
            var source = new SourceName { Header = Header.For<SourceName>(1, path.Source.Adapter, path.Source.Id) };
            if (GetSourceName(ref source) != 0 || !string.Equals(source.Name, monitor, StringComparison.OrdinalIgnoreCase)) continue;
            var white = new WhiteLevel { Header = Header.For<WhiteLevel>(11, path.Target.Adapter, path.Target.Id) };
            int error = GetWhite(ref white);
            if (error != 0) throw new Win32Exception(error, "Windows could not read the HDR monitor's SDR white level.");
            if (white.Level > 0) return white.Level;
        }
        throw new InvalidOperationException("The HDR display changed during capture. Please try the snip again.");
    }

    internal static PathInfo[] ActivePaths()
    {
        const uint activePaths = 2;
        for (int attempt = 0; attempt < 3; attempt++)
        {
            int error = GetDisplayConfigBufferSizes(activePaths, out uint pathCount, out uint modeCount);
            if (error != 0) throw new Win32Exception(error);
            var paths = new PathInfo[pathCount];
            IntPtr modes = Marshal.AllocHGlobal(checked((int)Math.Max(1, modeCount) * 64));
            try
            {
                error = QueryDisplayConfig(activePaths, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero);
                if (error == 122) continue;
                if (error != 0) throw new Win32Exception(error);
                return paths[..(int)pathCount];
            }
            finally { Marshal.FreeHGlobal(modes); }
        }
        throw new InvalidOperationException("Display topology changed during capture.");
    }
    [StructLayout(LayoutKind.Sequential)] internal struct Luid { public uint Low; public int High; }
    [StructLayout(LayoutKind.Sequential)] internal struct Header {
        public uint Type, Size; public Luid Adapter; public uint Id;
        public static Header For<T>(uint type, Luid adapter, uint id) => new() { Type = type, Size = (uint)Marshal.SizeOf<T>(), Adapter = adapter, Id = id };
    }
    [StructLayout(LayoutKind.Sequential)] internal struct SourceInfo { public Luid Adapter; public uint Id, Mode, Status; }
    [StructLayout(LayoutKind.Sequential)] internal struct Rational { public uint Numerator, Denominator; }
    [StructLayout(LayoutKind.Sequential)] internal struct TargetInfo {
        public Luid Adapter; public uint Id, Mode, Technology, Rotation, Scaling; public Rational Refresh;
        public uint ScanLine; public int Available; public uint Status;
    }
    [StructLayout(LayoutKind.Sequential)] internal struct PathInfo { public SourceInfo Source; public TargetInfo Target; public uint Flags; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] internal struct SourceName {
        public Header Header; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
    }

    [StructLayout(LayoutKind.Sequential)] internal struct WhiteLevel { public Header Header; public uint Level; }

    [DllImport("user32.dll")] internal static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
    [DllImport("user32.dll")] internal static extern int QueryDisplayConfig(uint flags, ref uint paths, [Out] PathInfo[] pathArray, ref uint modes, IntPtr modeArray, IntPtr topology);
    [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")] internal static extern int GetSourceName(ref SourceName data);
    [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")] internal static extern int GetWhite(ref WhiteLevel data);
}
