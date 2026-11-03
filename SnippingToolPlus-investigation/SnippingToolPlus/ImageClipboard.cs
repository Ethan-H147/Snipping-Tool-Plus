using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SnippingToolPlus;

internal static class ImageClipboard
{
    internal static void SetImage(Bitmap image)
    {
        using var png = new MemoryStream();
        image.Save(png, ImageFormat.Png);
        png.Position = 0;
        using var dib = CreateDibV5(image);
        var data = new DataObject();
        data.SetData("PNG", false, png);
        data.SetData(DataFormats.GetFormat(17).Name, false, dib); // CF_DIBV5 with an explicit alpha mask
        data.SetData(DataFormats.Bitmap, true, image);
        Clipboard.SetDataObject(data, true, 0, 0);
    }

    internal static MemoryStream CreateDibV5(Bitmap image)
    {
        using var pixels = new Bitmap(image.Width, image.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(pixels))
        {
            graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
            graphics.DrawImage(image, new Rectangle(Point.Empty, pixels.Size),
                new Rectangle(Point.Empty, image.Size), GraphicsUnit.Pixel);
        }
        var bits = pixels.LockBits(new Rectangle(Point.Empty, pixels.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] bytes = new byte[checked(image.Width * image.Height * 4)];
        try
        {
            for (int y = 0; y < image.Height; y++)
                Marshal.Copy(bits.Scan0 + y * bits.Stride, bytes, y * image.Width * 4, image.Width * 4);
        }
        finally { pixels.UnlockBits(bits); }
        var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
        {
            writer.Write(124u); writer.Write(image.Width); writer.Write(-image.Height);
            writer.Write((ushort)1); writer.Write((ushort)32); writer.Write(3u);
            writer.Write(bytes.Length); writer.Write(0); writer.Write(0); writer.Write(0u); writer.Write(0u);
            writer.Write(0x00ff0000u); writer.Write(0x0000ff00u); writer.Write(0x000000ffu); writer.Write(0xff000000u);
            writer.Write(0x73524742u); // LCS_sRGB
            writer.Write(new byte[36]); writer.Write(0u); writer.Write(0u); writer.Write(0u);
            writer.Write(4u); writer.Write(0u); writer.Write(0u); writer.Write(0u);
            writer.Write(bytes);
        }
        stream.Position = 0;
        return stream;
    }
}
