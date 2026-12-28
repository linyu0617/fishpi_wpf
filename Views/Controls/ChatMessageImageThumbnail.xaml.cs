using System.Windows;
using System.Windows.Controls;
using FishPi.Desktop.Services.Media;
using FishPi.Desktop.Views.Dialogs;

namespace FishPi.Desktop.Views.Controls;

public partial class ChatMessageImageThumbnail : UserControl
{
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
    }

    private static void OnImageUrlChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        _ = ((ChatMessageImageThumbnail)d).LoadThumbnailAsync();

    private async Task LoadThumbnailAsync()
    {
        LoadingOverlay.Visibility = Visibility.Visible;
        FailedOverlay.Visibility = Visibility.Collapsed;
        ThumbnailImage.Source = null;

        var loader = ChatImageLoader.Current;
        if (loader is null || string.IsNullOrWhiteSpace(ImageUrl))
        {
            LoadingOverlay.Visibility = Visibility.Collapsed;
            FailedOverlay.Visibility = Visibility.Visible;
            return;
        }

        var bitmap = await loader.GetThumbnailAsync(ImageUrl).ConfigureAwait(true);
        LoadingOverlay.Visibility = Visibility.Collapsed;
        if (bitmap is null)
        {
            FailedOverlay.Visibility = Visibility.Visible;
            return;
        }

        ThumbnailImage.Source = bitmap;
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