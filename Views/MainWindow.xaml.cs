using System.ComponentModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Shell;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.ViewModels;
using FishPi.Desktop.Views.Dialogs;

namespace FishPi.Desktop.Views;

public partial class MainWindow : Window
{
    private const double ComposerMinHeight = 64;
    private const double ComposerMaxHeight = 240;
    private const double ComposerDefaultHeight = 88;
    private const double ComposerHeightWithAttachment = 156;
    private const double ComposerToolsPanelWidth = 280;

    private readonly MainViewModel _viewModel;
    private bool _scrollToEndScheduled;
    private bool _pinChatScrollToBottom = true;
    private ScrollViewer? _messagesScrollViewer;
    private bool _isComposerToolsPanelOpen;
    private bool _isResizingComposer;
    private double _composerResizeStartY;
    private double _composerResizeStartHeight;
    private double _composerHeightBeforeAttachment = ComposerDefaultHeight;
    private bool _composerExpandedForAttachment;
    private int _composerMentionStartIndex = -1;
    private bool _suppressComposerMentionSync;
    private TaskbarItemInfo? _taskbarItemInfo;
    private static readonly ImageSource UnreadTaskbarOverlay = CreateUnreadTaskbarOverlay();

    public MainWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
        WindowWorkAreaHelper.Attach(this);
        _taskbarItemInfo = new TaskbarItemInfo();
        TaskbarItemInfo = _taskbarItemInfo;

        StateChanged += (_, _) => UpdateMaximizeChromeGlyph();
        Activated += (_, _) =>
        {
            _viewModel.NotifyMainWindowActivated();
            TaskbarAttention.StopFlash(this);
        };
        Deactivated += (_, _) => _viewModel.NotifyMainWindowDeactivated();
        _viewModel.TaskbarAttentionRequested += OnTaskbarAttentionRequested;

        ((INotifyCollectionChanged)_viewModel.Messages).CollectionChanged += OnMessagesCollectionChanged;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        Loaded += OnLoadedAsync;
        Closed += OnClosed;

        ComposerEmojiPanel.InsertMarkdown += (_, markdown) =>
        {
            InsertComposerText(markdown);
            ComposerEmojiPopup.IsOpen = false;
        };

        ComposerMentionPanel.MentionPicked += (_, userName) =>
        {
            ApplyComposerMention(userName);
        };

        _viewModel.RequestInsertComposerMention += InsertComposerMentionAtEnd;
    }

    private void UpdateMaximizeChromeGlyph() =>
        MaximizeButton.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";

    private void OnClosed(object? sender, EventArgs e)
    {
        ((INotifyCollectionChanged)_viewModel.Messages).CollectionChanged -= OnMessagesCollectionChanged;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel.RequestInsertComposerMention -= InsertComposerMentionAtEnd;
        _viewModel.TaskbarAttentionRequested -= OnTaskbarAttentionRequested;
        TaskbarAttention.StopFlash(this);
        _viewModel.StopMessagePolling();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.TaskbarAttentionUnreadCount))
        {
            UpdateTaskbarUnreadOverlay();
        }

        if (e.PropertyName == nameof(MainViewModel.IsSending) && !_viewModel.IsSending)
        {
            ScheduleComposerFocus();
        }

        if (e.PropertyName == nameof(MainViewModel.IsChatLoading) && !_viewModel.IsChatLoading)
        {
            _pinChatScrollToBottom = true;
            ScheduleScrollMessagesToEnd();
        }

        if (e.PropertyName is nameof(MainViewModel.ComposerAttachmentPreview)
            or nameof(MainViewModel.HasComposerAttachmentPreview))
        {
            ApplyComposerHeightForAttachment();
        }
    }

    private void ScheduleComposerFocus()
    {
        Dispatcher.BeginInvoke(
            static (MainWindow window) =>
            {
                if (!window.ComposerTextBox.IsVisible || !window.ComposerTextBox.IsEnabled)
                {
                    return;
                }

                window.ComposerTextBox.Focus();
                Keyboard.Focus(window.ComposerTextBox);
            },
            DispatcherPriority.Input,
            this);
    }

    private void OnMessagesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!_pinChatScrollToBottom)
        {
            return;
        }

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
                window.MessagesListBox.ScheduleScrollChatToEnd(window.Dispatcher);
            },
            DispatcherPriority.Loaded,
            this);
    }

    private void HookMessagesScrollViewer()
    {
        if (_messagesScrollViewer is not null)
        {
            return;
        }

        _messagesScrollViewer = ListBoxScrollExtensions.GetScrollViewer(MessagesListBox);
        if (_messagesScrollViewer is null)
        {
            return;
        }

        _messagesScrollViewer.ScrollChanged += OnMessagesScrollChanged;
    }

    private void OnMessagesScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (_messagesScrollViewer is null)
        {
            return;
        }

        if (e.ExtentHeightChange > 0 && _pinChatScrollToBottom)
        {
            ScheduleScrollMessagesToEnd();
            return;
        }

        if (_messagesScrollViewer.ScrollableHeight <= 0)
        {
            return;
        }

        var atBottom = _messagesScrollViewer.VerticalOffset >= _messagesScrollViewer.ScrollableHeight - 48;
        if (atBottom)
        {
            _pinChatScrollToBottom = true;
            return;
        }

        if (e.VerticalChange < -0.5)
        {
            _pinChatScrollToBottom = false;
        }
    }

    private void ComposerResizeGrip_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isResizingComposer = true;
        _composerExpandedForAttachment = false;
        _composerResizeStartY = e.GetPosition(this).Y;
        _composerResizeStartHeight = ComposerBorder.ActualHeight;
        ComposerResizeGrip.CaptureMouse();
        e.Handled = true;
    }

    private void ComposerResizeGrip_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isResizingComposer || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var currentY = e.GetPosition(this).Y;
        var nextHeight = _composerResizeStartHeight + (_composerResizeStartY - currentY);
        ComposerBorder.Height = Math.Clamp(nextHeight, ComposerMinHeight, ComposerMaxHeight);
    }

    private void ComposerResizeGrip_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        EndComposerResize();
    }

    private void ComposerResizeGrip_LostMouseCapture(object sender, MouseEventArgs e)
    {
        EndComposerResize();
    }

    private void EndComposerResize()
    {
        if (!_isResizingComposer)
        {
            return;
        }

        _isResizingComposer = false;
        if (ComposerResizeGrip.IsMouseCaptured)
        {
            ComposerResizeGrip.ReleaseMouseCapture();
        }
    }

    private void ApplyComposerHeightForAttachment()
    {
        if (_viewModel.HasComposerAttachmentPreview)
        {
            if (!_composerExpandedForAttachment)
            {
                _composerHeightBeforeAttachment = double.IsNaN(ComposerBorder.Height)
                    || ComposerBorder.Height <= 0
                    ? ComposerBorder.ActualHeight
                    : ComposerBorder.Height;
                if (_composerHeightBeforeAttachment < ComposerMinHeight)
                {
                    _composerHeightBeforeAttachment = ComposerDefaultHeight;
                }

                _composerExpandedForAttachment = true;
            }

            var target = Math.Max(_composerHeightBeforeAttachment, ComposerHeightWithAttachment);
            ComposerBorder.Height = Math.Clamp(target, ComposerMinHeight, ComposerMaxHeight);
            return;
        }

        if (!_composerExpandedForAttachment)
        {
            return;
        }

        _composerExpandedForAttachment = false;
        ComposerBorder.Height = Math.Clamp(
            _composerHeightBeforeAttachment,
            ComposerMinHeight,
            ComposerMaxHeight);
    }

    private void ComposerToolsButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isComposerToolsPanelOpen)
        {
            CloseComposerToolsPanel();
        }
        else
        {
            OpenComposerToolsPanel();
        }
    }

    private void ComposerToolsSidePanelBackdrop_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_isComposerToolsPanelOpen)
        {
            CloseComposerToolsPanel();
        }
    }

    private void ComposerToolsSidePanelClose_Click(object sender, RoutedEventArgs e)
    {
        CloseComposerToolsPanel();
        e.Handled = true;
    }

    private void OpenComposerToolsPanel()
    {
        _isComposerToolsPanelOpen = true;
        ComposerToolsSidePanelBackdrop.Visibility = Visibility.Visible;
        ComposerToolsSidePanel.Visibility = Visibility.Visible;
        ComposerToolsSidePanelTransform.X = ComposerToolsPanelWidth;

        var animation = new DoubleAnimation
        {
            From = ComposerToolsPanelWidth,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(240),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        };
        ComposerToolsSidePanelTransform.BeginAnimation(TranslateTransform.XProperty, animation);
    }

    private void CloseComposerToolsPanel()
    {
        if (!_isComposerToolsPanelOpen)
        {
            return;
        }

        _isComposerToolsPanelOpen = false;
        ComposerToolsSidePanelBackdrop.Visibility = Visibility.Collapsed;

        var animation = new DoubleAnimation
        {
            From = ComposerToolsSidePanelTransform.X,
            To = ComposerToolsPanelWidth,
            Duration = TimeSpan.FromMilliseconds(200),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
        };
        animation.Completed += (_, _) =>
        {
            if (!_isComposerToolsPanelOpen)
            {
                ComposerToolsSidePanel.Visibility = Visibility.Collapsed;
                ComposerToolsSidePanelTransform.BeginAnimation(TranslateTransform.XProperty, null);
                ComposerToolsSidePanelTransform.X = ComposerToolsPanelWidth;
            }
        };
        ComposerToolsSidePanelTransform.BeginAnimation(TranslateTransform.XProperty, animation);
    }

    private void SendScheduleButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.HasComposerText || _viewModel.IsSending)
        {
            return;
        }

        SendSchedulePopup.IsOpen = !SendSchedulePopup.IsOpen;
    }

    private void SendScheduleMenuItem_Click(object sender, RoutedEventArgs e) =>
        SendSchedulePopup.IsOpen = false;

    private void ComposerTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (ComposerMentionPopup.IsOpen && e.Key == Key.Escape)
        {
            ComposerMentionPopup.IsOpen = false;
            e.Handled = true;
            return;
        }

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

    private void ComposerTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressComposerMentionSync || _viewModel.IsSending)
        {
            return;
        }

        SyncComposerMentionPopup();
    }

    private void ComposerMentionPopup_Closed(object? sender, EventArgs e)
    {
        _composerMentionStartIndex = -1;
        _viewModel.ComposerMentionPanel.CancelPendingLoad();
    }

    private void ComposerEmojiButton_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsSending)
        {
            return;
        }

        var opening = !ComposerEmojiPopup.IsOpen;
        ComposerEmojiPopup.IsOpen = opening;
        if (opening)
        {
            _ = _viewModel.ComposerEmojiPanel.LoadCommand.ExecuteAsync(null);
        }
    }

    private void ComposerAtButton_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsSending)
        {
            return;
        }

        ComposerEmojiPopup.IsOpen = false;
        var text = ComposerTextBox.Text ?? string.Empty;
        var caret = ComposerTextBox.CaretIndex;
        if (!ComposerMentionContext.TryParse(text, caret, out _))
        {
            InsertComposerText("@");
            caret = ComposerTextBox.CaretIndex;
            text = ComposerTextBox.Text ?? string.Empty;
        }

        OpenComposerMentionPopup(text, caret, reloadOnline: true);
    }

    private void ComposerRedPacketButton_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsSending)
        {
            return;
        }

        var text = ComposerShortcutMessages.Format("red-packet");
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        InsertComposerText(text);
    }

    private async void ComposerScreenshotButton_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsSending || _viewModel.IsComposerAttachmentUploading)
        {
            return;
        }

        try
        {
            var source = ScreenRegionCaptureWindow.PickRegion();
            if (source is not null)
            {
                Clipboard.SetImage(source);
                await _viewModel.AttachScreenshotAsync(source).ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            _viewModel.ShowTransientStatus($"截图失败：{ex.Message}");
        }
        finally
        {
            Activate();
            ScheduleComposerFocus();
        }
    }

    private void InsertComposerText(string text)
    {
        if (string.IsNullOrEmpty(text) || _viewModel.IsSending)
        {
            return;
        }

        var caret = ComposerTextBox.CaretIndex;
        var current = ComposerTextBox.Text ?? string.Empty;
        caret = Math.Clamp(caret, 0, current.Length);
        _suppressComposerMentionSync = true;
        try
        {
            ComposerTextBox.Text = current.Insert(caret, text);
            ComposerTextBox.CaretIndex = caret + text.Length;
        }
        finally
        {
            _suppressComposerMentionSync = false;
        }

        ComposerTextBox.Focus();
        Keyboard.Focus(ComposerTextBox);
        SyncComposerMentionPopup();
    }

    private void SyncComposerMentionPopup()
    {
        var text = ComposerTextBox.Text ?? string.Empty;
        var caret = ComposerTextBox.CaretIndex;
        if (ComposerMentionContext.TryParse(text, caret, out _))
        {
            OpenComposerMentionPopup(text, caret);
            return;
        }

        if (ComposerMentionPopup.IsOpen)
        {
            ComposerMentionPopup.IsOpen = false;
        }
    }

    private void OpenComposerMentionPopup(string text, int caret, bool reloadOnline = false)
    {
        if (!ComposerMentionContext.TryParse(text, caret, out var parsed))
        {
            return;
        }

        _composerMentionStartIndex = parsed.AtIndex;
        ComposerEmojiPopup.IsOpen = false;
        _viewModel.ComposerMentionPanel.ApplyChatNicknameHints(_viewModel.Messages);
        _viewModel.ComposerMentionPanel.SetPrefix(parsed.Prefix);
        var opening = !ComposerMentionPopup.IsOpen;
        ComposerMentionPopup.IsOpen = true;
        if (opening || reloadOnline)
        {
            _ = _viewModel.ComposerMentionPanel.EnsureLoadedAsync();
        }
    }

    private void InsertComposerMentionAtEnd(string userName)
    {
        if (string.IsNullOrWhiteSpace(userName) || _viewModel.IsSending)
        {
            return;
        }

        ComposerEmojiPopup.IsOpen = false;
        ComposerMentionPopup.IsOpen = false;

        var trimmed = userName.Trim();
        var insert = $"@{trimmed} ";
        var text = ComposerTextBox.Text ?? string.Empty;
        if (text.Length > 0 && !char.IsWhiteSpace(text[^1]))
        {
            text += " ";
        }

        text += insert;
        _suppressComposerMentionSync = true;
        try
        {
            ComposerTextBox.Text = text;
            ComposerTextBox.CaretIndex = text.Length;
        }
        finally
        {
            _suppressComposerMentionSync = false;
        }

        ScheduleComposerFocus();
    }

    private void ApplyComposerMention(string userName)
    {
        if (string.IsNullOrWhiteSpace(userName) || _viewModel.IsSending)
        {
            return;
        }

        var trimmed = userName.Trim();
        var text = ComposerTextBox.Text ?? string.Empty;
        var caret = ComposerTextBox.CaretIndex;
        var atIndex = _composerMentionStartIndex;
        if (atIndex < 0 || atIndex >= text.Length || text[atIndex] != '@')
        {
            if (!ComposerMentionContext.TryParse(text, caret, out var ctx))
            {
                InsertComposerText($"@{trimmed} ");
                ComposerMentionPopup.IsOpen = false;
                return;
            }

            atIndex = ctx.AtIndex;
            caret = Math.Clamp(caret, atIndex + 1, text.Length);
        }

        var insert = $"@{trimmed} ";
        var end = Math.Clamp(caret, atIndex + 1, text.Length);
        var updated = text.Remove(atIndex, end - atIndex).Insert(atIndex, insert);
        _suppressComposerMentionSync = true;
        try
        {
            ComposerTextBox.Text = updated;
            ComposerTextBox.CaretIndex = atIndex + insert.Length;
        }
        finally
        {
            _suppressComposerMentionSync = false;
        }

        ComposerMentionPopup.IsOpen = false;
        ComposerTextBox.Focus();
        Keyboard.Focus(ComposerTextBox);
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void MaximizeButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void OnTaskbarAttentionRequested() => TaskbarAttention.StartFlash(this);

    private void UpdateTaskbarUnreadOverlay()
    {
        if (_taskbarItemInfo is null)
        {
            return;
        }

        var count = _viewModel.TaskbarAttentionUnreadCount;
        if (count <= 0)
        {
            _taskbarItemInfo.Overlay = null;
            return;
        }

        _taskbarItemInfo.Overlay = UnreadTaskbarOverlay;
    }

    private static ImageSource CreateUnreadTaskbarOverlay()
    {
        const int size = 16;
        var drawing = new GeometryDrawing(
            new SolidColorBrush(Color.FromRgb(0xE5, 0x45, 0x45)),
            new Pen(Brushes.White, 1),
            new EllipseGeometry(new Point(size / 2.0, size / 2.0), size / 2.0 - 1, size / 2.0 - 1));
        drawing.Freeze();
        var image = new DrawingImage(drawing);
        image.Freeze();
        return image;
    }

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
        HookMessagesScrollViewer();
        try
        {
            await _viewModel.InitializeCommand.ExecuteAsync(null);
            UpdateTaskbarUnreadOverlay();
            _pinChatScrollToBottom = true;
            ScheduleScrollMessagesToEnd();
        }
        catch (Exception ex)
        {
            _viewModel.ChatStatusLine = $"加载聊天室时出错：{ex.Message}";
        }
    }
}