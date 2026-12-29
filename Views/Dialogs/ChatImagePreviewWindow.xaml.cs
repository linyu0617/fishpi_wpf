using System.Windows;
using System.Windows.Input;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Services.Media;

namespace FishPi.Desktop.Views.Dialogs;

public partial class ChatImagePreviewWindow : Window
{
    private GifImageAnimator? _gifAnimator;

    public ChatImagePreviewWindow(Window? owner, string imageUrl)
    {
        Owner = owner;
        InitializeComponent();
        Closed += (_, _) => _gifAnimator?.Dispose();
        _ = LoadAsync(imageUrl);
    }

    private async Task LoadAsync(string imageUrl)
    {
        var loader = ChatImageLoader.Current;
        if (loader is null)
        {
            return;
        }

        _gifAnimator?.Dispose();
        _gifAnimator = null;
        PreviewImage.Source = null;

        var bytes = await loader.GetImageBytesAsync(imageUrl).ConfigureAwait(true);
        if (bytes is null)
        {
            return;
        }

        if (GifImageAnimator.IsGif(bytes))
        {
            _gifAnimator = new GifImageAnimator(PreviewImage);
            _gifAnimator.Start(bytes);
            return;
        }

        PreviewImage.Source = ChatImageLoader.CreateBitmapFromBytes(bytes, 1920);
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => Close();
}