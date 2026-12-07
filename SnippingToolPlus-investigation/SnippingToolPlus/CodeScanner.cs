using System.Drawing.Imaging;
using ZXing;

namespace SnippingToolPlus;

internal static class CodeScanner
{
    internal static Uri? WebLink(string text)
    {
        string address = text.Trim();
        if (address.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))) return null;
        if (address.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) address = "https://" + address;
        if ((!address.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
             !address.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) || address.Contains('\\')) return null;
        return Uri.TryCreate(address, UriKind.Absolute, out var uri) &&
            uri.Host.Length > 0
            ? uri : null;
    }

    internal static unsafe Result? Read(Bitmap image)
    {
        int width = image.Width, height = image.Height;
        var luminance = new byte[checked(width * height)];
        var pixels = image.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        try
        {
            for (int y = 0; y < height; y++)
            {
                byte* pixel = (byte*)pixels.Scan0 + y * pixels.Stride;
                for (int x = 0; x < width; x++, pixel += 4)
                {
                    // Composite premultiplied pixels onto white for free-form snips.
                    int gray = (77 * pixel[2] + 150 * pixel[1] + 29 * pixel[0]) >> 8;
                    luminance[y * width + x] = (byte)(gray + 255 - pixel[3]);
                }
            }
        }
        finally { image.UnlockBits(pixels); }

        var reader = new BarcodeReaderGeneric { AutoRotate = true, Options = { TryHarder = true, TryInverted = true } };
        return reader.Decode(luminance, width, height, RGBLuminanceSource.BitmapFormat.Gray8);
    }
}
