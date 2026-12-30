using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.ViewModels;
using FishPi.Desktop.Views;

namespace FishPi.Desktop.Views.Controls;

public partial class ChatMessageBubble : UserControl
{
    private readonly DispatcherTimer _repeatHideTimer = new()
    {
        Interval = TimeSpan.FromMilliseconds(220),
    };

    public ChatMessageBubble()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            ApplyRepeatIcon();
            ApplyQuoteIcon();
        };
        Unloaded += (_, _) => _repeatHideTimer.Stop();
        _repeatHideTimer.Tick += (_, _) =>
        {
            _repeatHideTimer.Stop();
            SetRepeatButtonVisible(false);
        };
    }

    private void RepeatHoverHost_OnMouseEnter(object sender, MouseEventArgs e)
    {
        _repeatHideTimer.Stop();
        SetRepeatButtonVisible(true);
    }

    private void RepeatHoverHost_OnMouseLeave(object sender, MouseEventArgs e)
    {
        _repeatHideTimer.Stop();
        _repeatHideTimer.Start();
    }

    private void SetRepeatButtonVisible(bool visible)
    {
        var item = DataContext as ChatMessageItemViewModel;
        var showRepeat = visible && item is { CanRepeat: true };
        RepeatChatMessageButton.Opacity = showRepeat ? 1 : 0;
        RepeatChatMessageButton.IsHitTestVisible = showRepeat;

        var isHall = Window.GetWindow(this)?.DataContext is MainViewModel { IsHallChatSession: true };
        var showQuote = visible && isHall && item is { CanQuote: true };
        SetQuoteButtonVisible(QuoteChatMessageButton, showQuote && item is { IsOutgoing: false });
        SetQuoteButtonVisible(OutgoingQuoteChatMessageButton, showQuote && item is { IsOutgoing: true });
    }

    private static void SetQuoteButtonVisible(Button button, bool show)
    {
        button.Opacity = show ? 1 : 0;
        button.IsHitTestVisible = show;
    }

    private void ApplyRepeatIcon()
    {
        var icon = ChatPlusOneIconSource.TryLoad();
        if (icon is null)
        {
            RepeatChatMessageIcon.Visibility = Visibility.Collapsed;
            RepeatChatMessageFallback.Visibility = Visibility.Visible;
            return;
        }

        RepeatChatMessageIcon.Source = icon;
        RepeatChatMessageIcon.Visibility = Visibility.Visible;
        RepeatChatMessageFallback.Visibility = Visibility.Collapsed;
    }

    private void ApplyQuoteIcon()
    {
        var icon = ChatQuoteIconSource.TryLoad();
        ApplyQuoteIconTo(QuoteChatMessageIcon, QuoteChatMessageFallback, icon);
        ApplyQuoteIconTo(OutgoingQuoteChatMessageIcon, OutgoingQuoteChatMessageFallback, icon);
    }

    private static void ApplyQuoteIconTo(Image image, TextBlock fallback, System.Windows.Media.ImageSource? icon)
    {
        if (icon is null)
        {
            image.Visibility = Visibility.Collapsed;
            fallback.Visibility = Visibility.Visible;
            return;
        }

        image.Source = icon;
        image.Visibility = Visibility.Visible;
        fallback.Visibility = Visibility.Collapsed;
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

    private async void RedPacketCard_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not ChatMessageItemViewModel item || !item.IsRedPacketKind)
        {
            return;
        }

        if (Window.GetWindow(this)?.DataContext is not MainViewModel viewModel)
        {
            return;
        }

        if (e.OriginalSource is DependencyObject source &&
            FindAncestor<Button>(source) is Button gestureButton &&
            TryReadGesture(gestureButton, out var gesture))
        {
            e.Handled = true;
            await viewModel.ClaimHallRockPaperScissorsAsync(item, gesture).ConfigureAwait(true);
            return;
        }

        viewModel.OpenHallRedPacketCommand.Execute(item);
    }

    private async void RockPaperScissorsGesture_OnClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is not Button button ||
            !TryReadGesture(button, out var gesture) ||
            DataContext is not ChatMessageItemViewModel item)
        {
            return;
        }

        if (Window.GetWindow(this)?.DataContext is MainViewModel viewModel)
        {
            await viewModel.ClaimHallRockPaperScissorsAsync(item, gesture).ConfigureAwait(true);
        }
    }

    private static bool TryReadGesture(Button button, out int gesture)
    {
        gesture = -1;
        return button.Tag switch
        {
            int value => RedPacketRules.IsValidGesture(value) && Assign(value, out gesture),
            string text => int.TryParse(text, out gesture) && RedPacketRules.IsValidGesture(gesture),
            _ => false,
        };
    }

    private static bool Assign(int value, out int gesture)
    {
        gesture = value;
        return true;
    }

    private static T? FindAncestor<T>(DependencyObject? current)
        where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
            {
                return match;
            }

            current = System.Windows.Media.VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}