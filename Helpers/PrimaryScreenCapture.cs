using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace FishPi.Desktop.Helpers;

public static class PrimaryScreenCapture
{
    public static VirtualScreenBounds GetVirtualScreenBounds()
    {
        var left = (int)SystemParameters.VirtualScreenLeft;
        var top = (int)SystemParameters.VirtualScreenTop;
        var width = (int)SystemParameters.VirtualScreenWidth;
        var height = (int)SystemParameters.VirtualScreenHeight;

        if (width <= 0 || height <= 0)
        {
            width = GetSystemMetrics(SmCxScreen);
            height = GetSystemMetrics(SmCyScreen);
            left = 0;
            top = 0;
        }

        return new VirtualScreenBounds(left, top, width, height);
    }

    public static BitmapSource CaptureVirtualScreen()
    {
        var bounds = GetVirtualScreenBounds();
        return CaptureScreenRegion(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
    }

    public static BitmapSource CaptureScreenRegion(int screenX, int screenY, int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            throw new InvalidOperationException("无效截图区域。");
        }

        using var bitmap = new Bitmap(width, height);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(screenX, screenY, 0, 0, new System.Drawing.Size(width, height));
        }

        return ToFrozenBitmapSource(bitmap);
    }

    public static BitmapSource Crop(BitmapSource source, Int32Rect rect)
    {
        rect = ClampRect(rect, source.PixelWidth, source.PixelHeight);
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            throw new InvalidOperationException("裁剪区域无效。");
        }

        var cropped = new CroppedBitmap(source, rect);
        cropped.Freeze();
        return cropped;
    }

    private static Int32Rect ClampRect(Int32Rect rect, int maxWidth, int maxHeight)
    {
        var x = Math.Clamp(rect.X, 0, Math.Max(0, maxWidth - 1));
        var y = Math.Clamp(rect.Y, 0, Math.Max(0, maxHeight - 1));
        var width = Math.Clamp(rect.Width, 0, maxWidth - x);
        var height = Math.Clamp(rect.Height, 0, maxHeight - y);
        return new Int32Rect(x, y, width, height);
    }

    private static BitmapSource ToFrozenBitmapSource(Bitmap bitmap)
    {
        var hBitmap = bitmap.GetHbitmap();
        try
        {
            var source = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        finally
        {
            DeleteObject(hBitmap);
        }
    }

    private const int SmCxScreen = 0;
    private const int SmCyScreen = 1;

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);
}

public readonly record struct VirtualScreenBounds(int Left, int Top, int Width, int Height);