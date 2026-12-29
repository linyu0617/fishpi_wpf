using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FishPi.Desktop.ViewModels;
using FishPi.Desktop.Views;

namespace FishPi.Desktop.Views.Controls;

public partial class FeatureNotificationMessageBubble : UserControl
{
    public FeatureNotificationMessageBubble()
    {
        InitializeComponent();
    }

    private void AvatarButton_OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement anchor || DataContext is not ChatMessageItemViewModel item)
        {
            return;
        }

        if (Window.GetWindow(this) is MainWindow mainWindow)
        {
            mainWindow.PlaceChatAuthorProfilePopup(anchor, item.IsOutgoing);
        }
    }
}