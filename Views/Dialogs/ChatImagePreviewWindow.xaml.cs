using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using FishPi.Desktop.Services.Media;

namespace FishPi.Desktop.Views.Dialogs;

public partial class ChatImagePreviewWindow : Window
{
    public ChatImagePreviewWindow(Window? owner, string imageUrl)
    {
        Owner = owner;
        InitializeComponent();
        _ = LoadAsync(imageUrl);
    }

    private async Task LoadAsync(string imageUrl)
    {
        var loader = ChatImageLoader.Current;
        if (loader is null)
        {
            return;
        }

        var bitmap = await loader.GetFullImageAsync(imageUrl).ConfigureAwait(true);
        if (bitmap is not null)
        {
            PreviewImage.Source = bitmap;
        }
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