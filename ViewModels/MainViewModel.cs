using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Auth;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Services.Auth;
using FishPi.Desktop.Services.Chat;
using FishPi.Desktop.Services.Http;
using FishPi.Desktop.Services.User;
using FishPi.Desktop.Views.Dialogs;

namespace FishPi.Desktop.ViewModels;

/// <summary>
/// 主窗口壳层 VM。后续按区域拆分为导航 / 会话列表 / 聊天区等。
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private const string DefaultNavOrgName = "测试企业";
    private const string SessionGroupPinned = "置顶";
    private const string SessionGroupGroupChat = "群聊";
    private const string HallSessionKey = "fishpi:hall";
    private const string HallSessionDefaultTitle = "摸鱼派 · 大厅";

    private const int InitialMessageCount = 40;
    private const int PollMessageBatchSize = 50;
    private const int MaxRetainedMessages = 300;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    private readonly IFishPiChatService _chatService;
    private readonly IFishPiUserService _userService;
    private readonly AccessTokenCoordinator _accessTokenCoordinator;
    private readonly AuthSession _authSession;
    private readonly CookieSessionStore _cookieSessionStore;
    private string _defaultProfileName = "用户";
    private readonly HashSet<string> _messageIds = new(StringComparer.Ordinal);
    private CancellationTokenSource? _pollCts;
    private string? _newestMessageId;
    private string? _lastTopicText;
    private int _onlineVisibleTotal;
    private string? _pendingSendIdempotencyKey;
    private SessionListItemViewModel _hallSessionItem = null!;

    public MainViewModel(
        AuthSession session,
        IFishPiChatService chatService,
        IFishPiUserService userService,
        AccessTokenCoordinator accessTokenCoordinator,
        CookieSessionStore cookieSessionStore)
    {
        _chatService = chatService;
        _userService = userService;
        _accessTokenCoordinator = accessTokenCoordinator;
        _authSession = session;
        _cookieSessionStore = cookieSessionStore;
        _defaultProfileName = string.IsNullOrWhiteSpace(session.DisplayUserName)
            ? "用户"
            : session.DisplayUserName.Trim();
        WindowTitle = string.IsNullOrWhiteSpace(session.DisplayUserName)
            ? "消息"
            : $"消息 - {session.DisplayUserName}";
        ChatHeaderLine = HallSessionDefaultTitle;
        ChatHeaderAvatarText = NavProfileDisplay.GetAvatarInitial(HallSessionDefaultTitle);
        ChatTopicLine = "话题：加载中…";
        InitializeNavItems();
        InitializeSessionList();
        ApplyLocalNavProfileDisplay();
    }

    public ObservableCollection<MainNavItemViewModel> NavItems { get; } = new();

    public ObservableCollection<SessionListGroupViewModel> SessionGroups { get; } = new();

    [ObservableProperty]
    private string _navAvatarInitial = string.Empty;

    [ObservableProperty]
    private string _navProfileName = string.Empty;

    [ObservableProperty]
    private string _navProfileOrg = DefaultNavOrgName;

    [ObservableProperty]
    private bool _isProfileLocalEditMode;

    [ObservableProperty]
    private string _profileEditDisplayName = string.Empty;

    [ObservableProperty]
    private string _profileEditOrgName = string.Empty;

    [ObservableProperty]
    private string _profileEditPhoneTail = string.Empty;

    [ObservableProperty]
    private string _navProfilePhoneTail = string.Empty;

    [ObservableProperty]
    private string _windowTitle = "消息";

    [ObservableProperty]
    private string _chatHeaderLine = "工作沟通";

    [ObservableProperty]
    private string _chatHeaderAvatarText = "摸鱼";

    [ObservableProperty]
    private string _chatTopicLine = "话题：加载中…";

    [ObservableProperty]
    private int _chatOnlineVisibleCount;

    [ObservableProperty]
    private string _chatStatusLine = string.Empty;

    [ObservableProperty]
    private bool _isChatLoading;

    [ObservableProperty]
    private string _draftMessage = string.Empty;

    [ObservableProperty]
    private bool _isSending;

    [ObservableProperty]
    private bool _isChatDetailEmpty;

    [ObservableProperty]
    private bool _isUserProfilePopupOpen;

    [ObservableProperty]
    private bool _isChatAuthorProfileOpen;

    [ObservableProperty]
    private bool _isProfilePopupForSelf;

    [ObservableProperty]
    private string _profilePopupAvatarInitial = string.Empty;

    [ObservableProperty]
    private string _profilePopupSubtitle = string.Empty;

    [ObservableProperty]
    private string _profileCardDisplayName = string.Empty;

    [ObservableProperty]
    private string _profileCardUserNumber = string.Empty;

    [ObservableProperty]
    private string _profileCardOnlineMinutes = string.Empty;

    [ObservableProperty]
    private string _profileCardTodayActivity = string.Empty;

    [ObservableProperty]
    private string _profileCardCheckInStatus = string.Empty;

    [ObservableProperty]
    private string _profileCardPoints = string.Empty;

    [ObservableProperty]
    private string _profileCardParkCoins = string.Empty;

    public ObservableCollection<ChatMessageItemViewModel> Messages { get; } = new();

    public void StopMessagePolling()
    {
        _pollCts?.Cancel();
        _pollCts?.Dispose();
        _pollCts = null;
        _accessTokenCoordinator.StopBackgroundRefresh();
    }

    [RelayCommand]
    private async Task ToggleUserProfilePopupAsync()
    {
        if (IsUserProfilePopupOpen)
        {
            IsUserProfilePopupOpen = false;
            IsProfileLocalEditMode = false;
            return;
        }

        IsProfileLocalEditMode = false;
        IsChatAuthorProfileOpen = false;
        IsProfilePopupForSelf = true;
        await RefreshUserProfileCardAsync().ConfigureAwait(true);
        ProfilePopupAvatarInitial = NavAvatarInitial;
        IsUserProfilePopupOpen = true;
    }

    [RelayCommand]
    private void BeginProfileLocalEdit()
    {
        ProfileEditDisplayName = NavProfileName;
        ProfileEditOrgName = NavProfileOrg;
        ProfileEditPhoneTail = NavProfilePhoneTail;
        IsProfileLocalEditMode = true;
    }

    [RelayCommand]
    private void CancelProfileLocalEdit() => IsProfileLocalEditMode = false;

    [RelayCommand]
    private void SaveProfileLocalEdit()
    {
        var editedName = ProfileEditDisplayName.Trim();
        var editedOrg = ProfileEditOrgName.Trim();
        var phoneDigits = new string(ProfileEditPhoneTail.Trim().Where(char.IsDigit).ToArray());
        string? phoneTail = phoneDigits.Length >= 4 ? phoneDigits[..4] : null;

        _cookieSessionStore.SaveNavProfileOverride(
            _authSession.DisplayUserName,
            editedName,
            editedOrg,
            phoneTail);
        ApplyLocalNavProfileDisplay();
        IsProfileLocalEditMode = false;
    }

    private async Task RefreshUserProfileCardAsync()
    {
        var card = await _userService.LoadProfileCardAsync().ConfigureAwait(true);
        ApplyProfileCard(card);
        ProfilePopupSubtitle = NavProfileOrg;

        if (!string.IsNullOrWhiteSpace(card.DisplayName))
        {
            _defaultProfileName = card.DisplayName.Trim();
        }

        ApplyLocalNavProfileDisplay();
    }

    [RelayCommand]
    private async Task OpenMessageAuthorProfileAsync(ChatMessageItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        IsUserProfilePopupOpen = false;
        IsProfileLocalEditMode = false;

        var loginName = item.AuthorLoginName;
        if (string.IsNullOrWhiteSpace(loginName))
        {
            if (item.IsOutgoing)
            {
                loginName = _authSession.LoginUserName;
            }
            else if (!string.Equals(item.AuthorAccountKey, "系统", StringComparison.Ordinal))
            {
                loginName = item.AuthorAccountKey;
            }
        }

        if (string.IsNullOrWhiteSpace(loginName))
        {
            return;
        }

        var isSelf = item.IsOutgoing
                     || IsSelfIdentityKey(loginName)
                     || IsSelfIdentityKey(item.AuthorAccountKey);

        IsProfilePopupForSelf = isSelf;

        var card = isSelf
            ? await _userService.LoadProfileCardAsync().ConfigureAwait(true)
            : await _userService.LoadPublicProfileCardAsync(loginName).ConfigureAwait(true);

        ApplyProfileCard(card);
        ProfilePopupAvatarInitial = NavProfileDisplay.GetAvatarInitial(card.DisplayName);

        if (isSelf)
        {
            ProfilePopupSubtitle = NavProfileOrg;
        }
        else if (!string.IsNullOrWhiteSpace(card.UserIntro))
        {
            ProfilePopupSubtitle = card.UserIntro;
        }
        else if (!string.IsNullOrWhiteSpace(card.SocialSummary))
        {
            ProfilePopupSubtitle = card.SocialSummary;
        }
        else if (!string.IsNullOrWhiteSpace(card.LoginUserName))
        {
            ProfilePopupSubtitle = $"@{card.LoginUserName}";
        }
        else
        {
            ProfilePopupSubtitle = string.Empty;
        }

        IsChatAuthorProfileOpen = true;
    }

    [RelayCommand]
    private void CloseChatAuthorProfile() => IsChatAuthorProfileOpen = false;

    private bool IsSelfIdentityKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        return BuildSelfIdentityKeys().Any(k =>
            !string.IsNullOrWhiteSpace(k) &&
            k.Trim().Equals(key.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private void ApplyProfileCard(Models.User.UserProfileCard card)
    {
        ProfileCardDisplayName = card.DisplayName;
        ProfileCardUserNumber = card.UserNumber;
        ProfileCardOnlineMinutes = card.OnlineMinutes;
        ProfileCardTodayActivity = card.TodayActivity;
        ProfileCardCheckInStatus = card.CheckInStatus;
        ProfileCardPoints = card.Points;
        ProfileCardParkCoins = card.ParkCoins;
    }

    private void ApplyLocalNavProfileDisplay()
    {
        var accountKey = _authSession.DisplayUserName;
        var local = _cookieSessionStore.LoadNavProfileOverride(accountKey);

        var displayName = !string.IsNullOrWhiteSpace(local?.DisplayName)
            ? local!.DisplayName!.Trim()
            : _defaultProfileName;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = "用户";
        }

        var orgName = !string.IsNullOrWhiteSpace(local?.OrgName)
            ? local!.OrgName!.Trim()
            : DefaultNavOrgName;

        NavProfileName = displayName;
        NavProfileOrg = orgName;
        NavProfilePhoneTail = !string.IsNullOrWhiteSpace(local?.PhoneTail) && local!.PhoneTail!.Length == 4
            ? local.PhoneTail
            : string.Empty;
        ProfileCardDisplayName = displayName;
        NavAvatarInitial = NavProfileDisplay.GetAvatarInitial(displayName);
    }

    [RelayCommand]
    private void CollapseSessionsAndClearChatPane()
    {
        foreach (var group in SessionGroups)
        {
            group.IsExpanded = false;
        }

        foreach (var group in SessionGroups)
        {
            foreach (var session in group.Items)
            {
                session.IsSelected = false;
            }
        }

        IsChatDetailEmpty = true;
    }

    [RelayCommand]
    private void SelectSessionItem(SessionListItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        IsChatDetailEmpty = false;

        foreach (var group in SessionGroups)
        {
            foreach (var session in group.Items)
            {
                session.IsSelected = ReferenceEquals(session, item);
            }
        }

        SyncChatHeaderFrom(item);
    }

    [RelayCommand]
    private void TogglePinSessionItem(SessionListItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        var destinationTitle = item.IsPinned ? item.HomeGroupTitle : SessionGroupPinned;
        MoveSessionItem(item, destinationTitle, insertAtTop: !item.IsPinned);
        item.IsPinned = !item.IsPinned;

        if (item.IsPinned)
        {
            FindSessionGroup(SessionGroupPinned).IsExpanded = true;
        }

        PersistSessionListEntry(item);

        if (item.IsSelected)
        {
            SyncChatHeaderFrom(item);
        }
    }

    [RelayCommand]
    private void RenameSessionItem(SessionListItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        var owner = Application.Current.MainWindow;
        var dialog = new PromptWindow(item.Title, "重命名") { Owner = owner };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        item.ApplyCustomTitle(dialog.ResultText);
        PersistSessionListEntry(item);

        if (item.IsSelected)
        {
            SyncChatHeaderFrom(item);
        }
    }

    private void SyncChatHeaderFrom(SessionListItemViewModel item)
    {
        ChatHeaderLine = item.Title;
        ChatHeaderAvatarText = item.AvatarText;
    }

    [RelayCommand]
    private void SelectNav(MainNavItemViewModel item)
    {
        foreach (var nav in NavItems)
        {
            nav.IsSelected = ReferenceEquals(nav, item);
        }
    }

    private void InitializeNavItems()
    {
        var defs = new (string Label, string IconFile)[]
        {
            ("千问办公", "NavQianwen"),
            ("消息", "NavMessage"),
            ("会议", "NavMeeting"),
            ("AI听记", "NavAiListen"),
            ("日历", "NavCalendar"),
            ("文档", "NavDocument"),
            ("待办", "NavTodo"),
            ("工作台", "NavWorkbench"),
            ("通讯录", "NavContacts"),
            ("更多", "NavMore"),
        };

        foreach (var (label, iconFile) in defs)
        {
            NavItems.Add(new MainNavItemViewModel(label, $"/Common/Image/Nav/{iconFile}.png"));
        }

        NavItems[1].IsSelected = true;
    }

    private void InitializeSessionList()
    {
        SessionGroups.Add(new SessionListGroupViewModel(SessionGroupPinned, isExpanded: false));
        SessionGroups.Add(new SessionListGroupViewModel("单聊", isExpanded: false));
        SessionGroups.Add(new SessionListGroupViewModel(SessionGroupGroupChat, isExpanded: true));
        SessionGroups.Add(new SessionListGroupViewModel("消息免打扰", isExpanded: false));
        SessionGroups.Add(new SessionListGroupViewModel("工作", isExpanded: false));
        SessionGroups.Add(new SessionListGroupViewModel("功能", isExpanded: false));

        _hallSessionItem = new SessionListItemViewModel(
            HallSessionKey,
            SessionGroupGroupChat,
            HallSessionDefaultTitle,
            "加载中…",
            isSelected: true);

        ApplyPersistedSessionListState(_hallSessionItem);
    }

    private void ApplyPersistedSessionListState(SessionListItemViewModel item)
    {
        var accountKey = _authSession.DisplayUserName;
        var saved = _cookieSessionStore.LoadSessionListEntry(accountKey, item.SessionKey);
        if (saved is not null)
        {
            item.ApplyCustomTitle(saved.CustomTitle);
            item.IsPinned = saved.IsPinned;
        }

        var groupTitle = item.IsPinned ? SessionGroupPinned : item.HomeGroupTitle;
        var group = FindSessionGroup(groupTitle);
        group.Items.Add(item);

        if (item.IsPinned)
        {
            group.IsExpanded = true;
        }

        if (item.IsSelected)
        {
            SyncChatHeaderFrom(item);
        }
    }

    private void MoveSessionItem(SessionListItemViewModel item, string destinationGroupTitle, bool insertAtTop)
    {
        var sourceGroup = SessionGroups.FirstOrDefault(g => g.Items.Contains(item));
        var destination = FindSessionGroup(destinationGroupTitle);
        if (sourceGroup is null || ReferenceEquals(sourceGroup, destination))
        {
            return;
        }

        var index = sourceGroup.Items.IndexOf(item);
        if (index < 0)
        {
            return;
        }

        sourceGroup.Items.RemoveAt(index);
        if (insertAtTop)
        {
            destination.Items.Insert(0, item);
        }
        else
        {
            destination.Items.Add(item);
        }
    }

    private SessionListGroupViewModel FindSessionGroup(string title) =>
        SessionGroups.First(g => string.Equals(g.Title, title, StringComparison.Ordinal));

    private void PersistSessionListEntry(SessionListItemViewModel item)
    {
        _cookieSessionStore.SaveSessionListEntry(
            _authSession.DisplayUserName,
            item.SessionKey,
            new LocalSessionListEntry
            {
                CustomTitle = item.CustomTitle,
                IsPinned = item.IsPinned,
            });
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        _accessTokenCoordinator.StartBackgroundRefresh();
        await RefreshUserProfileCardAsync().ConfigureAwait(true);
        await LoadChatRoomAsync().ConfigureAwait(true);
        StartMessagePolling();
    }

    [RelayCommand(CanExecute = nameof(CanSendMessage))]
    private async Task SendMessageAsync()
    {
        var text = DraftMessage.Trim();
        if (text.Length == 0)
        {
            return;
        }

        var idempotencyKey = _pendingSendIdempotencyKey ?? Guid.NewGuid().ToString("N");
        IsSending = true;

        try
        {
            var result = await _chatService.SendMessageAsync(text, idempotencyKey).ConfigureAwait(true);

            if (result.RequiresConfirmation)
            {
                _pendingSendIdempotencyKey = idempotencyKey;
                ChatStatusLine = result.ErrorMessage ?? "内容需确认，请再次点击发送。";
                return;
            }

            _pendingSendIdempotencyKey = null;

            if (!result.IsSuccess)
            {
                ChatStatusLine = result.ErrorMessage ?? "发送失败。";
                return;
            }

            DraftMessage = string.Empty;
            ChatStatusLine = string.Empty;
            await PollNewMessagesAsync(CancellationToken.None).ConfigureAwait(true);
        }
        finally
        {
            IsSending = false;
        }
    }

    private bool CanSendMessage() => !IsSending && !string.IsNullOrWhiteSpace(DraftMessage);

    partial void OnDraftMessageChanged(string value) => SendMessageCommand.NotifyCanExecuteChanged();

    partial void OnIsSendingChanged(bool value) => SendMessageCommand.NotifyCanExecuteChanged();

    private void StartMessagePolling()
    {
        StopMessagePolling();
        _pollCts = new CancellationTokenSource();
        _ = RunMessagePollLoopAsync(_pollCts.Token);
    }

    private async Task RunMessagePollLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timer = new PeriodicTimer(PollInterval);
            var tick = 0;
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(true))
            {
                tick++;
                await PollNewMessagesAsync(cancellationToken).ConfigureAwait(true);

                if (tick % 30 == 0)
                {
                    await RefreshRoomMetaAsync(cancellationToken).ConfigureAwait(true);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 窗口关闭时正常结束。
        }
        catch (Exception ex)
        {
            ChatStatusLine = $"轮询中断：{ex.Message}";
        }
    }

    private async Task PollNewMessagesAsync(CancellationToken cancellationToken)
    {
        var fetch = await _chatService
            .GetMessagesAsync(PollMessageBatchSize, _newestMessageId, cancellationToken)
            .ConfigureAwait(true);

        if (!fetch.IsSuccess)
        {
            ChatStatusLine = $"拉取新消息失败：{fetch.ErrorMessage}";
            return;
        }

        if (fetch.Messages.Count == 0)
        {
            return;
        }

        foreach (var message in fetch.Messages)
        {
            var id = message.Id;
            if (string.IsNullOrEmpty(id))
            {
                id = message.CreatedAt > 0 ? $"t:{message.CreatedAt}" : Guid.NewGuid().ToString("N");
            }

            if (!_messageIds.Add(id))
            {
                continue;
            }

            AppendMessageItem(message);
            _newestMessageId = id;
        }

        TrimMessageBuffer();
        UpdateHallSessionPreview();
    }

    private async Task RefreshRoomMetaAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _chatService.LoadRoomSnapshotAsync(1, cancellationToken).ConfigureAwait(true);
        if (!string.IsNullOrWhiteSpace(snapshot.TopicText))
        {
            _lastTopicText = snapshot.TopicText;
        }

        _onlineVisibleTotal = snapshot.OnlineVisibleTotal;
        UpdateTopicLine();
    }

    private async Task LoadChatRoomAsync()
    {
        if (IsChatLoading)
        {
            return;
        }

        IsChatLoading = true;
        ChatStatusLine = string.Empty;

        try
        {
            var snapshot = await _chatService.LoadRoomSnapshotAsync(InitialMessageCount).ConfigureAwait(true);

            _lastTopicText = snapshot.TopicText;
            _onlineVisibleTotal = snapshot.OnlineVisibleTotal;
            UpdateTopicLine();

            Messages.Clear();
            _messageIds.Clear();
            _newestMessageId = null;

            var skippedWithoutId = 0;
            foreach (var message in snapshot.Messages)
            {
                var id = message.Id;
                if (string.IsNullOrEmpty(id))
                {
                    id = message.CreatedAt > 0
                        ? $"t:{message.CreatedAt}"
                        : Guid.NewGuid().ToString("N");
                    skippedWithoutId++;
                }

                if (!_messageIds.Add(id))
                {
                    continue;
                }

                AppendMessageItem(message);
                _newestMessageId = id;
            }

            if (!string.IsNullOrWhiteSpace(snapshot.LoadError))
            {
                ChatStatusLine = $"部分接口异常：{snapshot.LoadError}";
            }
            else if (Messages.Count == 0 && snapshot.Messages.Count == 0)
            {
                ChatStatusLine = "聊天室暂无消息。";
            }
            else if (Messages.Count == 0)
            {
                ChatStatusLine = $"消息未展示（接口 {snapshot.Messages.Count} 条，有效 ID 0 条）。";
            }
            else
            {
                ChatStatusLine = skippedWithoutId > 0
                    ? $"已加载 {Messages.Count} 条（{skippedWithoutId} 条缺少 ID）。"
                    : string.Empty;
            }

            UpdateHallSessionPreview();
        }
        catch (Exception ex)
        {
            ChatStatusLine = $"加载失败：{ex.Message}";
        }
        finally
        {
            IsChatLoading = false;
        }
    }

    private void TrimMessageBuffer()
    {
        while (Messages.Count > MaxRetainedMessages)
        {
            var removed = Messages[0];
            Messages.RemoveAt(0);
            _messageIds.Remove(removed.MessageId);
        }
    }

    private void UpdateHallSessionPreview()
    {
        if (_hallSessionItem is null)
        {
            return;
        }

        if (Messages.Count == 0)
        {
            _hallSessionItem.Subtitle = "暂无消息";
            _hallSessionItem.LastMessageTimeText = string.Empty;
            return;
        }

        var last = Messages[^1];
        _hallSessionItem.Subtitle = last.DisplayText;
        _hallSessionItem.LastMessageTimeText = SessionListTimeFormat.FormatLastMessageTime(last.CreatedAt);
    }

    private IEnumerable<string?> BuildSelfIdentityKeys() =>
    [
        _authSession.LoginUserName,
        _authSession.DisplayUserName,
        NavProfileName,
        _defaultProfileName,
    ];

    private void AppendMessageItem(ChatMessageDto message)
    {
        var item = CreateMessageItem(message);
        ChatMessageLayout.ApplyContinuationLayout(item, Messages.Count > 0 ? Messages[^1] : null);
        Messages.Add(item);
    }

    private ChatMessageItemViewModel CreateMessageItem(ChatMessageDto message)
    {
        try
        {
            return ChatMessagePresentation.FromDto(message, BuildSelfIdentityKeys());
        }
        catch
        {
            var id = message.Id ?? Guid.NewGuid().ToString("N");
            var createdAt = SessionListTimeFormat.FromApiCreatedAt(message.CreatedAt);
            var author = ChatAuthorDisplay.ResolveName(message.Author);
            var authorKey = ChatMessageLayout.ResolveAuthorAccountKey(message.Author);
            var isOutgoing = ChatMessageLayout.IsOutgoingMessage(message.Author, BuildSelfIdentityKeys());
            var raw = ChatMessageContentReader.GetPrimaryMarkdownOrText(message) ?? "[消息解析失败]";
            var loginName = message.Author?.UserName?.Trim();
            return new ChatMessageItemViewModel(
                id,
                createdAt,
                author,
                authorKey,
                loginName,
                isOutgoing,
                ChatMessageDisplayKind.Text,
                previewText: $"{author}：{raw}",
                segments: new[] { new ChatMessageSegment { Kind = ChatMessageSegmentKind.Plain, Text = raw } });
        }
    }

    private void UpdateTopicLine()
    {
        var topic = string.IsNullOrWhiteSpace(_lastTopicText) ? "(暂无话题)" : _lastTopicText;
        ChatTopicLine = $"话题：{topic}";
        ChatOnlineVisibleCount = _onlineVisibleTotal;
    }

}