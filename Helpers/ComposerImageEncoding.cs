using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FishPi.Desktop.Helpers;

public static class ComposerImageEncoding
{
    public static byte[] ToPngBytes(ImageSource source)
    {
        if (source is not BitmapSource bitmap)
        {
            throw new InvalidOperationException("仅支持位图截图。");
        }

        BitmapSource encoded = bitmap;
        if (bitmap.Format != PixelFormats.Bgra32 && bitmap.Format != PixelFormats.Pbgra32)
        {
            encoded = new FormatConvertedBitmap(bitmap, PixelFormats.Pbgra32, null, 0);
        }

        if (encoded.CanFreeze && !encoded.IsFrozen)
        {
            encoded.Freeze();
        }

        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(encoded));
        using var stream = new MemoryStream();
        png.Save(stream);
        return stream.ToArray();
    }
}