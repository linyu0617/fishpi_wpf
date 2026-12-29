using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace FishPi.Desktop.Helpers;

/// <summary>
/// 在 WPF <see cref="Image"/> 上播放 GIF（按处置方法合成帧，避免黑块/残影）。
/// </summary>
public sealed class GifImageAnimator : IDisposable
{
    private readonly Image _image;
    private GifBitmapDecoder? _decoder;
    private DispatcherTimer? _timer;
    private int _frameIndex;

    private RenderTargetBitmap? _canvas;
    private RenderTargetBitmap? _restoreCanvas;
    private WriteableBitmap? _presentationBitmap;
    private byte[]? _presentationPixels;
    private int _presentationStride;
    private int _canvasWidth;
    private int _canvasHeight;
    private int _previousDisposal;
    private Int32Rect _previousFrameRect;

    public GifImageAnimator(Image image) => _image = image;

    public static bool IsGif(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= 6 &&
        bytes[0] == (byte)'G' &&
        bytes[1] == (byte)'I' &&
        bytes[2] == (byte)'F';

    public void Start(byte[] bytes)
    {
        Stop();

        using var stream = new MemoryStream(bytes);
        _decoder = new GifBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        if (_decoder.Frames.Count == 0)
        {
            return;
        }

        (_canvasWidth, _canvasHeight) = GetCanvasSize(_decoder);
        _canvas = CreateTransparentCanvas(_canvasWidth, _canvasHeight);
        _restoreCanvas = null;
        _previousDisposal = 0;
        _previousFrameRect = Int32Rect.Empty;
        EnsurePresentationSurface();

        _frameIndex = 0;
        RenderFrame(_frameIndex);

        if (_decoder.Frames.Count == 1)
        {
            return;
        }

        var firstFrame = _decoder.Frames[0];
        _timer = new DispatcherTimer { Interval = GetFrameDelay(firstFrame) };
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    public void Stop()
    {
        if (_timer is not null)
        {
            _timer.Tick -= OnTimerTick;
            _timer.Stop();
            _timer = null;
        }

        _decoder = null;
        _frameIndex = 0;
        _canvas = null;
        _restoreCanvas = null;
        _presentationBitmap = null;
        _presentationPixels = null;
        _presentationStride = 0;
        _previousDisposal = 0;
        _previousFrameRect = Int32Rect.Empty;
    }

    public void Dispose() => Stop();

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_decoder is null || _decoder.Frames.Count == 0 || _timer is null)
        {
            return;
        }

        _frameIndex = (_frameIndex + 1) % _decoder.Frames.Count;
        var frame = _decoder.Frames[_frameIndex];
        RenderFrame(_frameIndex);
        _timer.Interval = GetFrameDelay(frame);
    }

    private void RenderFrame(int frameIndex)
    {
        if (_decoder is null || _canvas is null)
        {
            return;
        }

        ApplyPreviousDisposal();

        var frame = _decoder.Frames[frameIndex];
        ReadFrameMetadata(frame, out var left, out var top, out var disposal);

        var frameWidth = frame.PixelWidth;
        var frameHeight = frame.PixelHeight;

        if (disposal == 3)
        {
            _restoreCanvas = CloneBitmap(_canvas);
        }

        ComposeOntoCanvas(ToBgra32(frame), left, top, frameWidth, frameHeight);
        PresentCanvas();

        _previousDisposal = disposal;
        _previousFrameRect = new Int32Rect(left, top, frameWidth, frameHeight);
    }

    private void EnsurePresentationSurface()
    {
        if (_presentationBitmap is not null &&
            _presentationBitmap.PixelWidth == _canvasWidth &&
            _presentationBitmap.PixelHeight == _canvasHeight)
        {
            return;
        }

        _presentationBitmap = new WriteableBitmap(
            _canvasWidth,
            _canvasHeight,
            96,
            96,
            PixelFormats.Pbgra32,
            null);
        _presentationStride = _canvasWidth * 4;
        _presentationPixels = new byte[_presentationStride * _canvasHeight];
        _image.Source = _presentationBitmap;
    }

    private void PresentCanvas()
    {
        if (_canvas is null || _presentationBitmap is null || _presentationPixels is null)
        {
            return;
        }

        _canvas.CopyPixels(_presentationPixels, _presentationStride, 0);
        _presentationBitmap.WritePixels(
            new Int32Rect(0, 0, _canvasWidth, _canvasHeight),
            _presentationPixels,
            _presentationStride,
            0);
    }

    private void ApplyPreviousDisposal()
    {
        if (_canvas is null)
        {
            return;
        }

        switch (_previousDisposal)
        {
            case 2 when _previousFrameRect.Width > 0 && _previousFrameRect.Height > 0:
                ClearRectangle(_previousFrameRect);
                break;
            case 3 when _restoreCanvas is not null:
                _canvas = CloneBitmap(_restoreCanvas);
                break;
        }
    }

    private void ComposeOntoCanvas(BitmapSource frame, int left, int top, int width, int height)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(_canvas, new Rect(0, 0, _canvasWidth, _canvasHeight));
            dc.DrawImage(frame, new Rect(left, top, width, height));
        }

        _canvas = RenderVisual(_canvasWidth, _canvasHeight, visual);
    }

    private void ClearRectangle(Int32Rect rect)
    {
        var full = new Rect(0, 0, _canvasWidth, _canvasHeight);
        var clip = new CombinedGeometry(
            GeometryCombineMode.Exclude,
            new RectangleGeometry(full),
            new RectangleGeometry(new Rect(rect.X, rect.Y, rect.Width, rect.Height)));

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.Transparent, null, full);
            dc.PushClip(clip);
            dc.DrawImage(_canvas, full);
            dc.Pop();
        }

        _canvas = RenderVisual(_canvasWidth, _canvasHeight, visual);
    }

    private static RenderTargetBitmap CreateTransparentCanvas(int width, int height)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, width, height));
        }

        return RenderVisual(width, height, visual);
    }

    private static RenderTargetBitmap RenderVisual(int width, int height, DrawingVisual visual)
    {
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    private static RenderTargetBitmap CloneBitmap(BitmapSource source)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(source, new Rect(0, 0, source.PixelWidth, source.PixelHeight));
        }

        return RenderVisual(source.PixelWidth, source.PixelHeight, visual);
    }

    private static (int Width, int Height) GetCanvasSize(GifBitmapDecoder decoder)
    {
        var width = decoder.Frames[0].PixelWidth;
        var height = decoder.Frames[0].PixelHeight;

        foreach (var frame in decoder.Frames)
        {
            ReadFrameMetadata(frame, out var left, out var top, out _);
            width = Math.Max(width, left + frame.PixelWidth);
            height = Math.Max(height, top + frame.PixelHeight);
        }

        return (width, height);
    }

    private static void ReadFrameMetadata(BitmapFrame frame, out int left, out int top, out int disposal)
    {
        left = 0;
        top = 0;
        disposal = 0;

        if (frame.Metadata is not BitmapMetadata metadata)
        {
            return;
        }

        try
        {
            if (metadata.ContainsQuery("/imgdesc/Left"))
            {
                left = Convert.ToInt32(metadata.GetQuery("/imgdesc/Left"));
            }

            if (metadata.ContainsQuery("/imgdesc/Top"))
            {
                top = Convert.ToInt32(metadata.GetQuery("/imgdesc/Top"));
            }

            if (metadata.ContainsQuery("/grctlext/Disposal"))
            {
                disposal = Convert.ToInt32(metadata.GetQuery("/grctlext/Disposal"));
            }
        }
        catch
        {
            // 元数据缺失时按全画布、无处置处理。
        }
    }

    private static BitmapSource ToBgra32(BitmapSource source)
    {
        if (source.Format == PixelFormats.Bgra32 || source.Format == PixelFormats.Pbgra32)
        {
            return source;
        }

        var converted = new FormatConvertedBitmap();
        converted.BeginInit();
        converted.Source = source;
        converted.DestinationFormat = PixelFormats.Bgra32;
        converted.EndInit();
        if (converted.CanFreeze)
        {
            converted.Freeze();
        }

        return converted;
    }

    private static TimeSpan GetFrameDelay(BitmapFrame frame)
    {
        const int defaultCentiseconds = 10;

        if (frame.Metadata is not BitmapMetadata metadata)
        {
            return TimeSpan.FromMilliseconds(defaultCentiseconds * 10);
        }

        try
        {
            if (!metadata.ContainsQuery("/grctlext/Delay"))
            {
                return TimeSpan.FromMilliseconds(defaultCentiseconds * 10);
            }

            var delay = metadata.GetQuery("/grctlext/Delay");
            var centiseconds = delay switch
            {
                ushort value => value,
                int value when value > 0 => (ushort)value,
                _ => defaultCentiseconds,
            };

            if (centiseconds == 0)
            {
                centiseconds = 1;
            }

            return TimeSpan.FromMilliseconds(centiseconds * 10);
        }
        catch
        {
            return TimeSpan.FromMilliseconds(defaultCentiseconds * 10);
        }
    }
}