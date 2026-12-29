using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FishPi.Desktop.Services.Media;

namespace FishPi.Desktop.Views.Controls;

/// <summary>异步加载表情缩略图（走 <see cref="ChatImageLoader"/> 缓存）。</summary>
public sealed class RemoteEmojiImage : Image
{
    public static readonly DependencyProperty ImageUrlProperty =
        DependencyProperty.Register(
            nameof(ImageUrl),
            typeof(string),
            typeof(RemoteEmojiImage),
            new PropertyMetadata(null, OnImageUrlChanged));

    public string? ImageUrl
    {
        get => (string?)GetValue(ImageUrlProperty);
        set => SetValue(ImageUrlProperty, value);
    }

    public RemoteEmojiImage()
    {
        Width = 22;
        Height = 22;
        SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
        Loaded += (_, _) => _ = LoadAsync();
        Unloaded += (_, _) => Source = null;
    }

    private static void OnImageUrlChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RemoteEmojiImage image)
        {
            _ = image.LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        var url = ImageUrl;
        if (string.IsNullOrWhiteSpace(url))
        {
            Source = null;
            return;
        }

        var loader = ChatImageLoader.Current;
        if (loader is null)
        {
            return;
        }

        var bitmap = await loader.GetEmojiBitmapAsync(url).ConfigureAwait(true);
        if (bitmap is not null && string.Equals(ImageUrl, url, StringComparison.Ordinal))
        {
            Source = bitmap;
        }
    }
}