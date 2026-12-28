using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _scrollToEndScheduled;

    public MainWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
        WindowWorkAreaHelper.Attach(this);

        StateChanged += (_, _) => UpdateMaximizeChromeGlyph();

        ((INotifyCollectionChanged)_viewModel.Messages).CollectionChanged += OnMessagesCollectionChanged;

        Loaded += OnLoadedAsync;
        Closed += OnClosed;
    }

    private void UpdateMaximizeChromeGlyph() =>
        MaximizeButton.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";

    private void OnClosed(object? sender, EventArgs e)
    {
        ((INotifyCollectionChanged)_viewModel.Messages).CollectionChanged -= OnMessagesCollectionChanged;
        _viewModel.StopMessagePolling();
    }

    private void OnMessagesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action is NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Reset)
        {
            ScheduleScrollMessagesToEnd();
        }
    }

    private void ScheduleScrollMessagesToEnd()
    {
        if (_scrollToEndScheduled)
        {
            return;
        }

        _scrollToEndScheduled = true;
        Dispatcher.BeginInvoke(
            static (MainWindow window) =>
            {
                window._scrollToEndScheduled = false;
                window.MessagesListBox.ScrollChatToEnd();
            },
            DispatcherPriority.Loaded,
            this);
    }

    private void ComposerTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None)
        {
            return;
        }

        if (_viewModel.SendMessageCommand.CanExecute(null))
        {
            _viewModel.SendMessageCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void MaximizeButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    internal void PlaceChatAuthorProfilePopup(FrameworkElement avatarAnchor, bool isOutgoing)
    {
        ChatAuthorProfilePopup.PlacementTarget = avatarAnchor;
        ChatAuthorProfilePopup.Placement = isOutgoing ? PlacementMode.Left : PlacementMode.Right;
        ChatAuthorProfilePopup.HorizontalOffset = isOutgoing ? -8 : 8;
        ChatAuthorProfilePopup.VerticalOffset = -6;
    }

    private async void OnLoadedAsync(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoadedAsync;
        UpdateMaximizeChromeGlyph();
        try
        {
            await _viewModel.InitializeCommand.ExecuteAsync(null);
            ScheduleScrollMessagesToEnd();
        }
        catch (Exception ex)
        {
            _viewModel.ChatStatusLine = $"加载聊天室时出错：{ex.Message}";
        }
    }
}