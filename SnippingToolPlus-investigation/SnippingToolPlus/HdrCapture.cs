using System.Diagnostics;
using System.Drawing.Imaging;
using SharpGen.Runtime;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace SnippingToolPlus;

internal static class HdrCapture
{
    // Desktop Duplication supplies linear scRGB (1.0 = 80 nits). The output is a
    // display-relative SDR sRGB bitmap for the overlay, PNG, clipboard and picker.
    internal static HashSet<string> CopyOutputs(Bitmap bitmap, Rectangle bounds)
    {
        for (int attempt = 0; ; attempt++)
        {
            try { return CopyCurrentOutputs(bitmap, bounds); }
            catch (SharpGenException error) when (attempt == 0 &&
                (error.ResultCode == Vortice.DXGI.ResultCode.AccessLost || error.ResultCode == Vortice.DXGI.ResultCode.WaitTimeout))
            { /* A display transition invalidates duplication. Re-enumerate once. */ }
        }
    }

    private static HashSet<string> CopyCurrentOutputs(Bitmap bitmap, Rectangle bounds)
    {
        var handled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var factory = DXGI.CreateDXGIFactory1<IDXGIFactory1>();
        for (uint i = 0; ; i++)
        {
            var result = factory.EnumAdapters1(i, out var adapter);
            if (result == Vortice.DXGI.ResultCode.NotFound) break;
            result.CheckError();
            using var adapterOwner = adapter;
            for (uint j = 0; ; j++)
            {
                result = adapter.EnumOutputs(j, out var output);
                if (result == Vortice.DXGI.ResultCode.NotFound) break;
                result.CheckError();
                using var owner = output;
                using var hdr = output.QueryInterfaceOrNull<IDXGIOutput6>();
                if (hdr == null) continue;
                var info = hdr.Description1;
                if (!info.AttachedToDesktop || info.ColorSpace != ColorSpaceType.RgbFullG2084NoneP2020) continue;
                var coords = info.DesktopCoordinates;
                var monitor = Rectangle.FromLTRB(coords.Left, coords.Top, coords.Right, coords.Bottom);
                var part = Rectangle.Intersect(bounds, monitor);
                if (part.Width <= 0 || part.Height <= 0) continue;
                var white = DisplayConfig.WhiteLevelFor(info.DeviceName);
                CopyMonitor(adapter, hdr, info.Rotation, monitor, part, bitmap, bounds.Location, EncodingFor(white));
                handled.Add(info.DeviceName);
            }
        }
        return handled;
    }

    private static void CopyMonitor(IDXGIAdapter adapter, IDXGIOutput6 output, ModeRotation rotation, Rectangle monitor,
        Rectangle part, Bitmap target, Point origin, byte[] encoding)
    {
        D3D11.D3D11CreateDevice(adapter, DriverType.Unknown, DeviceCreationFlags.BgraSupport,
            new[] { FeatureLevel.Level_11_0, FeatureLevel.Level_10_1, FeatureLevel.Level_10_0 },
            out var device, out ID3D11DeviceContext context).CheckError();
        using var deviceOwner = device;
        using var contextOwner = context;
        using var duplication = output.DuplicateOutput1(device, new[] { Format.R16G16B16A16_Float });
        var timer = Stopwatch.StartNew();
        while (timer.ElapsedMilliseconds < 1200)
        {
            duplication.AcquireNextFrame((uint)Math.Max(1, 1200 - timer.ElapsedMilliseconds), out var info, out var resource).CheckError();
            try
            {
                using var frame = resource;
                if (info.LastPresentTime == 0) continue; // Only the hardware pointer changed.
                using var texture = frame.QueryInterface<ID3D11Texture2D>();
                var desc = texture.Description;
                bool turned = rotation is ModeRotation.Rotate90 or ModeRotation.Rotate270;
                if (desc.Format != Format.R16G16B16A16_Float ||
                    desc.Width != (turned ? monitor.Height : monitor.Width) || desc.Height != (turned ? monitor.Width : monitor.Height))
                    throw new InvalidOperationException("Windows did not supply the expected HDR desktop format or size. Try the capture again.");
                desc.Usage = ResourceUsage.Staging;
                desc.BindFlags = BindFlags.None;
                desc.MiscFlags = ResourceOptionFlags.None;
                desc.CPUAccessFlags = CpuAccessFlags.Read;
                using var staging = device.CreateTexture2D(desc);
                context.CopyResource(staging, texture);
                var mapped = context.Map(staging, 0, MapMode.Read, Vortice.Direct3D11.MapFlags.None);
                try
                {
                    var destination = new Rectangle(part.X - origin.X, part.Y - origin.Y, part.Width, part.Height);
                    var bits = target.LockBits(destination, ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                    try { ConvertRows(mapped, bits, part, monitor, rotation, encoding); }
                    finally { target.UnlockBits(bits); }
                }
                finally { context.Unmap(staging, 0); }
                return;
            }
            finally { duplication.ReleaseFrame().CheckError(); }
        }
        throw new TimeoutException("The HDR monitor did not supply a desktop frame. Try the capture again.");
    }

    private static unsafe void ConvertRows(MappedSubresource source, BitmapData target, Rectangle part,
        Rectangle monitor, ModeRotation rotation, byte[] table)
    {
        int stride = checked((int)source.RowPitch / sizeof(ushort));
        int dx = part.X - monitor.X;
        for (int row = 0; row < part.Height; row++)
        {
            int dy = part.Y - monitor.Y + row;
            // Duplication textures are unrotated. Walk the source along the displayed scanline.
            (int start, int step) = rotation switch
            {
                ModeRotation.Rotate90 => ((monitor.Width - 1 - dx) * stride + dy * 4, -stride),
                ModeRotation.Rotate180 => ((monitor.Height - 1 - dy) * stride + (monitor.Width - 1 - dx) * 4, -4),
                ModeRotation.Rotate270 => (dx * stride + (monitor.Height - 1 - dy) * 4, stride),
                _ => (dy * stride + dx * 4, 4)
            };
            ushort* pixel = (ushort*)source.DataPointer + start;
            byte* dst = (byte*)target.Scan0 + row * target.Stride;
            for (int x = 0; x < part.Width; x++, pixel += step, dst += 4)
            {
                dst[0] = table[pixel[2]]; dst[1] = table[pixel[1]]; dst[2] = table[pixel[0]]; dst[3] = 255;
            }
        }
    }

    private static readonly object tableLock = new();
    private static uint cachedWhite;
    private static byte[]? cachedTable;

    internal static byte[] EncodingFor(uint white)
    {
        ArgumentOutOfRangeException.ThrowIfZero(white);
        lock (tableLock)
        {
            if (cachedWhite == white && cachedTable != null) return cachedTable;
            var table = new byte[65536];
            // Negative channels clip to zero. Values beyond SDR white clip to 255.
            for (int i = 0; i <= 0x7c00; i++)
            {
                double linear = (double)BitConverter.UInt16BitsToHalf((ushort)i) * 1000 / white;
                double value = linear >= 1 ? 1 : linear <= 0.0031308 ? 12.92 * linear : 1.055 * Math.Pow(linear, 1 / 2.4) - 0.055;
                table[i] = (byte)Math.Round(value * 255);
            }
            cachedWhite = white;
            return cachedTable = table;
        }
    }
}
