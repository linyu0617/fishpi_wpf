using System.Windows;
using System.Windows.Controls;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Services.Media;
using FishPi.Desktop.Views.Dialogs;

namespace FishPi.Desktop.Views.Controls;

public partial class ChatMessageImageThumbnail : UserControl
{
    private GifImageAnimator? _gifAnimator;
    private int _loadSerial;
    public static readonly DependencyProperty ImageUrlProperty =
        DependencyProperty.Register(
            nameof(ImageUrl),
            typeof(string),
            typeof(ChatMessageImageThumbnail),
            new PropertyMetadata(null, OnImageUrlChanged));

    public string? ImageUrl
    {
        get => (string?)GetValue(ImageUrlProperty);
        set => SetValue(ImageUrlProperty, value);
    }

    public ChatMessageImageThumbnail()
    {
        InitializeComponent();
        Loaded += (_, _) => _ = LoadThumbnailAsync();
        Unloaded += (_, _) =>
        {
            _loadSerial++;
            ClearImagePresentation();
        };
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible &&
                IsLoaded &&
                ThumbnailImage.Source is null &&
                LoadingOverlay.Visibility != Visibility.Visible)
            {
                _ = LoadThumbnailAsync();
            }
        };
    }

    private static void OnImageUrlChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ChatMessageImageThumbnail control && control.IsLoaded)
        {
            _ = control.LoadThumbnailAsync();
        }
    }

    private async Task LoadThumbnailAsync()
    {
        var serial = ++_loadSerial;
        LoadingOverlay.Visibility = Visibility.Visible;
        FailedOverlay.Visibility = Visibility.Collapsed;
        ClearImagePresentation();

        var loader = ChatImageLoader.Current;
        var imageUrl = ImageUrl;
        if (loader is null || string.IsNullOrWhiteSpace(imageUrl))
        {
            LoadingOverlay.Visibility = Visibility.Collapsed;
            FailedOverlay.Visibility = Visibility.Visible;
            return;
        }

        var bytes = await loader.GetImageBytesAsync(imageUrl).ConfigureAwait(true);
        if (serial != _loadSerial || !IsLoaded)
        {
            return;
        }

        LoadingOverlay.Visibility = Visibility.Collapsed;
        if (bytes is null)
        {
            FailedOverlay.Visibility = Visibility.Visible;
            return;
        }

        if (GifImageAnimator.IsGif(bytes))
        {
            _gifAnimator = new GifImageAnimator(ThumbnailImage);
            _gifAnimator.Start(bytes);
            return;
        }

        var bitmap = ChatImageLoader.CreateBitmapFromBytes(bytes, 320);
        if (bitmap is null)
        {
            FailedOverlay.Visibility = Visibility.Visible;
            return;
        }

        ThumbnailImage.Source = bitmap;
    }

    private void ClearImagePresentation()
    {
        _gifAnimator?.Dispose();
        _gifAnimator = null;
        ThumbnailImage.Source = null;
    }

    private void ThumbnailButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ImageUrl))
        {
            return;
        }

        var owner = Window.GetWindow(this);
        var preview = new ChatImagePreviewWindow(owner, ImageUrl);
        preview.ShowDialog();
    }
}