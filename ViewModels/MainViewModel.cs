using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Auth;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Models.Messages;
using FishPi.Desktop.Services.Auth;
using FishPi.Desktop.Services.Chat;
using FishPi.Desktop.Services.Messages;
using FishPi.Desktop.Services.Notifications;
using FishPi.Desktop.Services.Http;
using FishPi.Desktop.Models.Notifications;
using FishPi.Desktop.Services.Media;
using FishPi.Desktop.Services.User;
using System.Windows.Media;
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
    private const string SessionGroupDirect = "单聊";
    private const string SessionGroupFeatures = "功能";
    private const string HallSessionKey = SessionModuleResolver.HallSessionKey;
    private const string HallSessionDefaultTitle = "摸鱼派 · 大厅";

    private const int InitialMessageCount = 40;
    private const int PollMessageBatchSize = 50;
    private const int MaxRetainedMessages = 300;
    private static readonly TimeSpan ChatPollInterval = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan NotificationPollInterval = TimeSpan.FromSeconds(5);

    private readonly IFishPiChatService _chatService;
    private readonly IFishPiRedPacketService _redPacketService;
    private readonly IFishPiPrivateMessageService _privateMessageService;
    private readonly IFishPiNotificationService _notificationService;
    private readonly IFishPiUploadService _uploadService;
    private readonly IFishPiUserService _userService;
    private readonly AccessTokenCoordinator _accessTokenCoordinator;
    private readonly AuthSession _authSession;
    private readonly CookieSessionStore _cookieSessionStore;
    private string _defaultProfileName = "用户";
    private readonly HashSet<string> _messageIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _claimingRedPacketIds = new(StringComparer.Ordinal);
    private CancellationTokenSource? _chatPollCts;
    private CancellationTokenSource? _notificationPollCts;
    private string? _newestMessageId;
    private string? _lastTopicText;
    private int _onlineVisibleTotal;
    private string? _pendingSendIdempotencyKey;
    private string? _pendingSendReplyToMessageId;
    private readonly Dictionary<Guid, ScheduledChatMessage> _scheduledSends = new();
    private readonly object _scheduledSendLock = new();
    private CancellationTokenSource? _scheduledPollCts;
    private CancellationTokenSource? _chatStatusClearCts;
    private static readonly TimeSpan TransientChatStatusDuration = TimeSpan.FromSeconds(4);
    private SessionListItemViewModel _hallSessionItem = null!;
    private string _activeSessionKey = HallSessionKey;
    private string? _currentUserId;
    private readonly Dictionary<string, SessionListItemViewModel> _dmSessionItems = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ChatUserBriefDto> _dmPeerProfiles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SessionListItemViewModel> _notificationSessionItems = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset?> _notificationActivityAt = new(StringComparer.Ordinal);
    private int _activeSessionLoadId;
    private int _trackedDmUnreadTotal;
    private int _trackedSystemUnread;
    private int _previousDmUnreadForFlash;
    private int _previousSystemUnreadForFlash;
    private bool _attentionBaselineReady;
    private bool _dmAttentionBaselineReady;
    private bool _systemAttentionBaselineReady;
    private bool _isMainWindowActive = true;
    private bool _isMainWindowMinimized;
    private readonly SemaphoreSlim _attentionSync = new(1, 1);

    public MainViewModel(
        AuthSession session,
        IFishPiChatService chatService,
        IFishPiRedPacketService redPacketService,
        IFishPiPrivateMessageService privateMessageService,
        IFishPiNotificationService notificationService,
        IFishPiUploadService uploadService,
        IFishPiUserService userService,
        AccessTokenCoordinator accessTokenCoordinator,
        CookieSessionStore cookieSessionStore,
        ComposerEmojiPanelViewModel composerEmojiPanel,
        ComposerMentionPanelViewModel composerMentionPanel,
        ComposerShortcutPanelViewModel composerShortcutPanel,
        HallSettingsPanelViewModel hallSettingsPanel,
        BreezemoonPanelViewModel breezemoonPanel)
    {
        _chatService = chatService;
        _redPacketService = redPacketService;
        _privateMessageService = privateMessageService;
        _notificationService = notificationService;
        _uploadService = uploadService;
        _userService = userService;
        _accessTokenCoordinator = accessTokenCoordinator;
        _authSession = session;
        _cookieSessionStore = cookieSessionStore;
        ComposerEmojiPanel = composerEmojiPanel;
        ComposerMentionPanel = composerMentionPanel;
        ComposerShortcutPanel = composerShortcutPanel;
        HallSettingsPanel = hallSettingsPanel;
        BreezemoonPanel = breezemoonPanel;
        ComposerShortcutPanel.BindShortcutSending(
            () => !IsSending,
            text => SendMessageCoreAsync(text, clearDraftOnSuccess: false));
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

    public ComposerEmojiPanelViewModel ComposerEmojiPanel { get; }

    public ComposerMentionPanelViewModel ComposerMentionPanel { get; }

    public ComposerShortcutPanelViewModel ComposerShortcutPanel { get; }

    public HallSettingsPanelViewModel HallSettingsPanel { get; }

    public BreezemoonPanelViewModel BreezemoonPanel { get; }

    public string HallTopicText =>
        string.IsNullOrWhiteSpace(_lastTopicText) ? "暂无话题" : _lastTopicText.Trim();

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
    private bool _isHallChatSession = true;

    [ObservableProperty]
    private bool _isNotificationSession;

    [ObservableProperty]
    private SessionModule _activeSessionModule = SessionModule.Chat;

    [ObservableProperty]
    private bool _chatHeaderUsesChannelAvatar;

    [ObservableProperty]
    private string _chatHeaderAvatarBackground = ChatUiConstants.ChatAvatarBackground;

    [ObservableProperty]
    private string _chatHeaderAvatarGlyph = string.Empty;

    /// <summary>聊天模块才显示输入区；功能模块共用消息列表但只读。</summary>
    public bool ShowChatComposer => IsChatModule;

    public bool IsChatModule => ActiveSessionModule == SessionModule.Chat;

    public bool IsFeatureModule => ActiveSessionModule == SessionModule.Feature;

    [ObservableProperty]
    private string _chatStatusLine = string.Empty;

    [ObservableProperty]
    private bool _isChatLoading;

    [ObservableProperty]
    private string _draftMessage = string.Empty;

    [ObservableProperty]
    private string? _composerQuoteMessageId;

    [ObservableProperty]
    private string _composerQuoteAuthor = string.Empty;

    [ObservableProperty]
    private string _composerQuotePreview = string.Empty;

    public bool HasComposerQuote =>
        IsHallChatSession && !string.IsNullOrWhiteSpace(ComposerQuoteMessageId);

    public string ComposerQuoteHeader =>
        string.IsNullOrWhiteSpace(ComposerQuoteAuthor) ? "引用" : $"引用 {ComposerQuoteAuthor}";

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

    [ObservableProperty]
    private string? _chatAuthorProfileLoginUserName;

    [ObservableProperty]
    private string? _chatAuthorProfilePeerId;

    public ObservableCollection<ChatMessageItemViewModel> Messages { get; } = new();

    public UserGuideViewModel UserGuide { get; } = new();

    [ObservableProperty]
    private bool _isUserGuideVisible;

    /// <summary>在输入框末尾插入 @用户名 时由主窗口处理光标与焦点。</summary>
    public event Action<string>? RequestInsertComposerMention;

    public event Action? RequestFocusComposer;

    /// <summary>单聊或系统通知未读增加且窗口非前台时，请求任务栏闪烁。</summary>
    public event Action? TaskbarAttentionRequested;

    /// <summary>提醒未读已清零，停止任务栏闪烁。</summary>
    public event Action? TaskbarAttentionCleared;

    [ObservableProperty]
    private int _taskbarAttentionUnreadCount;

    public void NotifyMainWindowActivated()
    {
        _isMainWindowActive = true;
        _isMainWindowMinimized = false;
    }

    public void NotifyMainWindowDeactivated() => _isMainWindowActive = false;

    public void NotifyMainWindowMinimized(bool minimized) => _isMainWindowMinimized = minimized;

    public bool ShowChatAuthorProfileActionBar =>
        IsChatAuthorProfileOpen && !IsProfilePopupForSelf;

    public bool ShowMentionChatAuthorButton =>
        ShowChatAuthorProfileActionBar
        && IsHallChatSession
        && !string.IsNullOrWhiteSpace(ChatAuthorProfileLoginUserName);

    public bool ShowDirectMessageFromProfileButton =>
        ShowChatAuthorProfileActionBar
        && !string.IsNullOrWhiteSpace(ChatAuthorProfilePeerId);

    public bool HasComposerText => !string.IsNullOrWhiteSpace(DraftMessage);

    public bool HasComposerAttachmentPreview => ComposerAttachmentPreview is not null;

    [ObservableProperty]
    private ImageSource? _composerAttachmentPreview;

    [ObservableProperty]
    private bool _isComposerAttachmentUploading;

    partial void OnComposerAttachmentPreviewChanged(ImageSource? value) =>
        OnPropertyChanged(nameof(HasComposerAttachmentPreview));

    public void StopMessagePolling()
    {
        _chatPollCts?.Cancel();
        _chatPollCts?.Dispose();
        _chatPollCts = null;
        _notificationPollCts?.Cancel();
        _notificationPollCts?.Dispose();
        _notificationPollCts = null;
        _scheduledPollCts?.Cancel();
        _scheduledPollCts?.Dispose();
        _scheduledPollCts = null;
        CancelChatStatusAutoClear();
        _accessTokenCoordinator.StopBackgroundRefresh();
    }

    public void ShowTransientStatus(string message) => SetTransientChatStatusLine(message);

    public async Task AttachScreenshotAsync(ImageSource capture)
    {
        if (IsSending)
        {
            return;
        }

        ComposerAttachmentPreview = capture;
        IsComposerAttachmentUploading = true;

        try
        {
            var bytes = await Task.Run(() => ComposerImageEncoding.ToPngBytes(capture)).ConfigureAwait(true);
            var url = await _uploadService
                .UploadPngAsync(bytes, "upload-1.png", CancellationToken.None)
                .ConfigureAwait(true);
            var markdown = ChatImageMarkdown.Format("截图", url);
            AppendDraftMarkdown(markdown);
            ShowTransientStatus("截图已进入输入框，剪贴板里也可继续使用");
        }
        catch (Exception ex)
        {
            ShowTransientStatus($"截图上传失败：{ex.Message}");
        }
        finally
        {
            IsComposerAttachmentUploading = false;
        }
    }

    [RelayCommand]
    private void RemoveComposerAttachment() => ComposerAttachmentPreview = null;

    private void AppendDraftMarkdown(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return;
        }

        var draft = DraftMessage ?? string.Empty;
        if (draft.Trim().Length > 0)
        {
            draft = draft.TrimEnd() + "\n";
        }

        DraftMessage = draft + markdown.Trim();
    }

    private void SetTransientChatStatusLine(string message)
    {
        CancelChatStatusAutoClear();
        ChatStatusLine = message;
        _chatStatusClearCts = new CancellationTokenSource();
        var token = _chatStatusClearCts.Token;
        _ = ClearChatStatusLineWhenUnchangedAsync(message, TransientChatStatusDuration, token);
    }

    private void CancelChatStatusAutoClear()
    {
        _chatStatusClearCts?.Cancel();
        _chatStatusClearCts?.Dispose();
        _chatStatusClearCts = null;
    }

    private async Task ClearChatStatusLineWhenUnchangedAsync(string message, TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken).ConfigureAwait(true);
            if (ChatStatusLine == message)
            {
                ChatStatusLine = string.Empty;
            }
        }
        catch (OperationCanceledException)
        {
            // 被更新的提示取代。
        }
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
        ApplyProfileCard(card, updateCurrentUserId: true);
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

        ChatAuthorProfileLoginUserName = card.LoginUserName ?? loginName;
        ChatAuthorProfilePeerId = isSelf ? null : card.UserId;
        IsChatAuthorProfileOpen = true;
        NotifyChatAuthorProfileActionsUi();
    }

    [RelayCommand]
    private async Task OpenHallMemberProfileAsync(string? userName)
    {
        if (!IsHallChatSession || string.IsNullOrWhiteSpace(userName))
        {
            return;
        }

        var loginName = userName.Trim();
        var isSelf = IsSelfIdentityKey(loginName);
        IsUserProfilePopupOpen = false;
        IsProfileLocalEditMode = false;
        IsProfilePopupForSelf = isSelf;

        var card = isSelf
            ? await _userService.LoadProfileCardAsync().ConfigureAwait(true)
            : await _userService.LoadPublicProfileCardAsync(loginName).ConfigureAwait(true);

        ApplyProfileCard(card);
        ProfilePopupAvatarInitial = NavProfileDisplay.GetAvatarInitial(card.DisplayName);
        ProfilePopupSubtitle = isSelf
            ? NavProfileOrg
            : !string.IsNullOrWhiteSpace(card.UserIntro)
                ? card.UserIntro
                : !string.IsNullOrWhiteSpace(card.SocialSummary)
                    ? card.SocialSummary
                    : !string.IsNullOrWhiteSpace(card.LoginUserName)
                        ? $"@{card.LoginUserName}"
                        : string.Empty;

        ChatAuthorProfileLoginUserName = card.LoginUserName ?? loginName;
        ChatAuthorProfilePeerId = isSelf ? null : card.UserId;
        IsChatAuthorProfileOpen = true;
        NotifyChatAuthorProfileActionsUi();
    }

    [RelayCommand]
    private void CloseChatAuthorProfile()
    {
        IsChatAuthorProfileOpen = false;
        ChatAuthorProfileLoginUserName = null;
        ChatAuthorProfilePeerId = null;
        NotifyChatAuthorProfileActionsUi();
    }

    [RelayCommand(CanExecute = nameof(CanMentionChatAuthorFromProfile))]
    private void MentionChatAuthorFromProfile()
    {
        var name = ChatAuthorProfileLoginUserName?.Trim();
        if (string.IsNullOrEmpty(name) || IsProfilePopupForSelf || IsSending)
        {
            return;
        }

        IsChatAuthorProfileOpen = false;
        RequestInsertComposerMention?.Invoke(name);
    }

    private bool CanMentionChatAuthorFromProfile() =>
        IsHallChatSession
        && !IsProfilePopupForSelf
        && !string.IsNullOrWhiteSpace(ChatAuthorProfileLoginUserName)
        && !IsSending;

    [RelayCommand(CanExecute = nameof(CanOpenDirectMessageFromProfile))]
    private async Task OpenDirectMessageFromProfileAsync()
    {
        if (IsProfilePopupForSelf)
        {
            return;
        }

        await SyncConversationListAsync().ConfigureAwait(true);

        var peerId = ResolveDmPeerIdForProfile(
            ChatAuthorProfilePeerId,
            ChatAuthorProfileLoginUserName);
        if (string.IsNullOrEmpty(peerId))
        {
            ChatStatusLine = "无法发起私聊：未能解析对方账号。";
            return;
        }

        IsChatAuthorProfileOpen = false;

        var item = await EnsureDmSessionItemAsync(
                peerId,
                ProfileCardDisplayName,
                ChatAuthorProfileLoginUserName)
            .ConfigureAwait(true);

        await SelectSessionItem(item).ConfigureAwait(true);
    }

    private bool CanOpenDirectMessageFromProfile() =>
        !IsProfilePopupForSelf
        && !string.IsNullOrWhiteSpace(ChatAuthorProfilePeerId)
        && !IsSending;

    partial void OnIsChatAuthorProfileOpenChanged(bool value) => NotifyChatAuthorProfileActionsUi();

    partial void OnIsProfilePopupForSelfChanged(bool value) => NotifyChatAuthorProfileActionsUi();

    partial void OnChatAuthorProfileLoginUserNameChanged(string? value) => NotifyChatAuthorProfileActionsUi();

    partial void OnChatAuthorProfilePeerIdChanged(string? value) => NotifyChatAuthorProfileActionsUi();

    partial void OnIsHallChatSessionChanged(bool value)
    {
        NotifyChatAuthorProfileActionsUi();
        QuoteChatMessageCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(HasComposerQuote));
    }

    private void NotifyChatAuthorProfileActionsUi()
    {
        OnPropertyChanged(nameof(ShowChatAuthorProfileActionBar));
        OnPropertyChanged(nameof(ShowMentionChatAuthorButton));
        OnPropertyChanged(nameof(ShowDirectMessageFromProfileButton));
        MentionChatAuthorFromProfileCommand.NotifyCanExecuteChanged();
        OpenDirectMessageFromProfileCommand.NotifyCanExecuteChanged();
    }

    private async Task<SessionListItemViewModel> EnsureDmSessionItemAsync(
        string peerId,
        string displayTitle,
        string? loginUserName)
    {
        if (_dmSessionItems.TryGetValue(peerId, out var existing))
        {
            return existing;
        }

        var detail = await _privateMessageService
            .GetConversationAsync(peerId, CancellationToken.None)
            .ConfigureAwait(true);
        if (detail?.EffectivePeer is { } peerFromApi)
        {
            _dmPeerProfiles[peerId] = peerFromApi;
        }
        else if (!string.IsNullOrWhiteSpace(loginUserName))
        {
            _dmPeerProfiles[peerId] = new ChatUserBriefDto
            {
                Id = peerId,
                UserName = loginUserName.Trim(),
                UserNickname = displayTitle.Trim(),
            };
        }

        var title = string.IsNullOrWhiteSpace(displayTitle) ? "私信" : displayTitle.Trim();
        var item = new SessionListItemViewModel(
            DmSessionKeys.ForPeer(peerId),
            SessionGroupDirect,
            title,
            "发一条消息开始聊天");

        _dmSessionItems[peerId] = item;
        ApplyPersistedSessionListState(item);
        return item;
    }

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

    private string? ResolveDmPeerIdForProfile(string? candidatePeerId, string? loginUserName)
    {
        if (!string.IsNullOrWhiteSpace(loginUserName))
        {
            var login = loginUserName.Trim();
            foreach (var (peerId, peer) in _dmPeerProfiles)
            {
                if (!string.IsNullOrWhiteSpace(peer.UserName)
                    && peer.UserName.Trim().Equals(login, StringComparison.OrdinalIgnoreCase))
                {
                    return peerId;
                }
            }

            foreach (var peerId in _dmSessionItems.Keys)
            {
                if (_dmPeerProfiles.TryGetValue(peerId, out var peer)
                    && !string.IsNullOrWhiteSpace(peer.UserName)
                    && peer.UserName.Trim().Equals(login, StringComparison.OrdinalIgnoreCase))
                {
                    return peerId;
                }
            }
        }

        return string.IsNullOrWhiteSpace(candidatePeerId) ? null : candidatePeerId.Trim();
    }

    private void ApplyProfileCard(Models.User.UserProfileCard card, bool updateCurrentUserId = false)
    {
        if (updateCurrentUserId && !string.IsNullOrWhiteSpace(card.UserId))
        {
            _currentUserId = card.UserId.Trim();
        }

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
    private async Task SelectSessionItem(SessionListItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        ExitUserGuideNavState();
        IsChatDetailEmpty = false;

        foreach (var group in SessionGroups)
        {
            foreach (var session in group.Items)
            {
                session.IsSelected = ReferenceEquals(session, item);
            }
        }

        _activeSessionKey = item.SessionKey;
        ApplyActiveSessionModule(item.SessionKey);
        ClearComposerQuote();
        ExpandHomeGroupForSession(item);
        SyncChatHeaderFrom(item);

        var loadId = Interlocked.Increment(ref _activeSessionLoadId);
        Messages.Clear();
        _messageIds.Clear();
        _newestMessageId = null;
        IsChatLoading = true;
        ChatStatusLine = string.Empty;

        try
        {
            await LoadActiveSessionAsync(loadId).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            if (loadId == _activeSessionLoadId)
            {
                ChatStatusLine = $"打开会话失败：{ex.Message}";
            }
        }
        finally
        {
            if (loadId == _activeSessionLoadId)
            {
                IsChatLoading = false;
            }
        }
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

        ApplySessionCustomTitle(item, dialog.ResultText);
    }

    [RelayCommand]
    private void EditHallRoomName()
    {
        if (!IsHallChatSession || _hallSessionItem is null)
        {
            return;
        }

        var owner = Application.Current.MainWindow;
        var dialog = new PromptWindow(_hallSessionItem.Title, "修改聊天室名称") { Owner = owner };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        ApplySessionCustomTitle(_hallSessionItem, dialog.ResultText);
    }

    [RelayCommand]
    private async Task EditHallTopicAsync()
    {
        if (!IsHallChatSession)
        {
            return;
        }

        var owner = Application.Current.MainWindow;
        var initial = string.IsNullOrWhiteSpace(_lastTopicText) ? string.Empty : _lastTopicText;
        var dialog = new PromptWindow(initial, "修改话题（消耗 16 积分）") { Owner = owner };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var result = await _chatService
            .UpdateTopicAsync(dialog.ResultText, Guid.NewGuid().ToString("N"))
            .ConfigureAwait(true);
        if (!result.Success)
        {
            ChatStatusLine = result.ErrorMessage ?? "修改话题失败。";
            return;
        }

        _lastTopicText = string.IsNullOrWhiteSpace(result.TopicText) ? dialog.ResultText : result.TopicText;
        UpdateTopicLine();
        var cost = result.Cost is > 0 ? result.Cost.Value : 16;
        ShowTransientStatus($"话题已更新，消耗 {cost} 积分。");
    }

    private void ApplySessionCustomTitle(SessionListItemViewModel item, string title)
    {
        item.ApplyCustomTitle(title);
        PersistSessionListEntry(item);

        if (item.IsSelected)
        {
            SyncChatHeaderFrom(item);
        }
    }

    partial void OnIsNotificationSessionChanged(bool value) => OnPropertyChanged(nameof(ShowChatComposer));

    partial void OnActiveSessionModuleChanged(SessionModule value)
    {
        OnPropertyChanged(nameof(IsChatModule));
        OnPropertyChanged(nameof(IsFeatureModule));
        OnPropertyChanged(nameof(ShowChatComposer));
        SendMessageCommand.NotifyCanExecuteChanged();
        ScheduleMessageCommand.NotifyCanExecuteChanged();
        RepeatChatMessageCommand.NotifyCanExecuteChanged();
        QuoteChatMessageCommand.NotifyCanExecuteChanged();
        QuoteBreezemoonCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(HasComposerQuote));
    }

    private void ApplyActiveSessionModule(string sessionKey)
    {
        ActiveSessionModule = SessionModuleResolver.Resolve(sessionKey);
        IsHallChatSession = SessionModuleResolver.IsHall(sessionKey);
        IsNotificationSession = ActiveSessionModule == SessionModule.Feature;
    }

    private void SyncChatHeaderFrom(SessionListItemViewModel item)
    {
        ChatHeaderLine = item.Title;
        HallSettingsPanel.ApplyRoomHeader(ChatHeaderLine, HallTopicText, _onlineVisibleTotal);
        if (item.UsesChannelAvatar)
        {
            ChatHeaderUsesChannelAvatar = true;
            ChatHeaderAvatarBackground = item.AvatarBackground;
            ChatHeaderAvatarGlyph = item.AvatarIconGlyph;
            ChatHeaderAvatarText = string.Empty;
            return;
        }

        ChatHeaderUsesChannelAvatar = false;
        ChatHeaderAvatarBackground = ChatUiConstants.ChatAvatarBackground;
        ChatHeaderAvatarGlyph = string.Empty;
        ChatHeaderAvatarText = item.AvatarText;
    }

    [RelayCommand]
    private void SelectNav(MainNavItemViewModel item)
    {
        foreach (var nav in NavItems)
        {
            nav.IsSelected = ReferenceEquals(nav, item);
        }

        IsUserGuideVisible = string.Equals(item.NavId, "NavDocument", StringComparison.Ordinal);
    }

    private void ExitUserGuideNavState()
    {
        if (!IsUserGuideVisible)
        {
            return;
        }

        IsUserGuideVisible = false;
        var messageNav = NavItems.FirstOrDefault(n =>
            string.Equals(n.NavId, "NavMessage", StringComparison.Ordinal));
        if (messageNav is not null)
        {
            foreach (var nav in NavItems)
            {
                nav.IsSelected = ReferenceEquals(nav, messageNav);
            }
        }
    }

    private void InitializeNavItems()
    {
        var defs = new (string Label, string IconFile, string NavId)[]
        {
            ("千问办公", "NavQianwen", "NavQianwen"),
            ("消息", "NavMessage", "NavMessage"),
            ("会议", "NavMeeting", "NavMeeting"),
            ("AI听记", "NavAiListen", "NavAiListen"),
            ("日历", "NavCalendar", "NavCalendar"),
            ("文档", "NavDocument", "NavDocument"),
            ("待办", "NavTodo", "NavTodo"),
            ("工作台", "NavWorkbench", "NavWorkbench"),
            ("通讯录", "NavContacts", "NavContacts"),
            ("更多", "NavMore", "NavMore"),
        };

        foreach (var (label, iconFile, navId) in defs)
        {
            NavItems.Add(new MainNavItemViewModel(label, $"/Common/Image/Nav/{iconFile}.png", navId));
        }

        NavItems[1].IsSelected = true;
    }

    private void InitializeSessionList()
    {
        SessionGroups.Add(new SessionListGroupViewModel(SessionGroupPinned, isExpanded: false));
        SessionGroups.Add(new SessionListGroupViewModel(SessionGroupGroupChat, isExpanded: true));
        SessionGroups.Add(new SessionListGroupViewModel(SessionGroupDirect, isExpanded: false));
        SessionGroups.Add(new SessionListGroupViewModel(SessionGroupFeatures, isExpanded: false));
        SessionGroups.Add(new SessionListGroupViewModel("消息免打扰", isExpanded: false));
        SessionGroups.Add(new SessionListGroupViewModel("工作", isExpanded: false));

        foreach (var group in SessionGroups)
        {
            group.EnsureItemsHooked();
        }

        _hallSessionItem = new SessionListItemViewModel(
            HallSessionKey,
            SessionGroupGroupChat,
            HallSessionDefaultTitle,
            "加载中…",
            isSelected: true);

        ApplyPersistedSessionListState(_hallSessionItem);
        InitializeNotificationSessions();
    }

    private void InitializeNotificationSessions()
    {
        foreach (var def in NotificationChannelDefinition.All)
        {
            var sessionKey = NotificationSessionKeys.ForChannel(def.Kind);
            var item = new SessionListItemViewModel(
                sessionKey,
                SessionGroupFeatures,
                def.Title,
                "暂无通知");
            item.ApplyChannelAvatar(def.IconGlyph, def.AvatarBackground, def.AvatarForeground);
            _notificationSessionItems[def.Kind] = item;
            ApplyPersistedSessionListState(item);
        }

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

    private void ExpandHomeGroupForSession(SessionListItemViewModel item)
    {
        var groupTitle = item.IsPinned ? SessionGroupPinned : item.HomeGroupTitle;
        FindSessionGroup(groupTitle).IsExpanded = true;
    }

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
        await SyncConversationListAsync().ConfigureAwait(true);
        await SyncNotificationChannelsAsync().ConfigureAwait(true);
        _activeSessionKey = HallSessionKey;
        ApplyActiveSessionModule(HallSessionKey);
        var loadId = Interlocked.Increment(ref _activeSessionLoadId);
        IsChatLoading = true;
        try
        {
            await LoadActiveSessionAsync(loadId).ConfigureAwait(true);
        }
        finally
        {
            IsChatLoading = false;
        }

        StartChatReceivePolling();
        StartNotificationReceivePolling();
        StartScheduledSendPolling();
    }

    [RelayCommand(CanExecute = nameof(CanSendMessage))]
    private async Task SendMessageAsync()
    {
        await SendMessageCoreAsync(
                DraftMessage.Trim(),
                clearDraftOnSuccess: true,
                replyToMessageId: HasComposerQuote ? ComposerQuoteMessageId : null)
            .ConfigureAwait(true);
    }

    [RelayCommand(CanExecute = nameof(CanQuoteChatMessage))]
    private void QuoteChatMessage(ChatMessageItemViewModel? item)
    {
        if (item is null || !CanQuoteChatMessage(item))
        {
            return;
        }

        ComposerQuoteMessageId = item.MessageId.Trim();
        ComposerQuoteAuthor = item.AuthorName;
        ComposerQuotePreview = item.QuotePreview;
        RequestFocusComposer?.Invoke();
    }

    private bool CanQuoteChatMessage(ChatMessageItemViewModel? item) =>
        IsHallChatSession
        && item is { CanQuote: true };

    [RelayCommand(CanExecute = nameof(CanQuoteBreezemoon))]
    private void QuoteBreezemoon(BreezemoonItemViewModel? item)
    {
        if (item is null || !CanQuoteBreezemoon(item) || string.IsNullOrWhiteSpace(item.QuoteMarkdown))
        {
            return;
        }

        AppendDraftMarkdown(item.QuoteMarkdown);
        RequestFocusComposer?.Invoke();
    }

    private bool CanQuoteBreezemoon(BreezemoonItemViewModel? item) =>
        IsChatModule && item is not null && !string.IsNullOrWhiteSpace(item.QuoteMarkdown);

    [RelayCommand]
    private void ClearComposerQuote()
    {
        ComposerQuoteMessageId = null;
        ComposerQuoteAuthor = string.Empty;
        ComposerQuotePreview = string.Empty;
    }

    partial void OnComposerQuoteMessageIdChanged(string? value)
    {
        OnPropertyChanged(nameof(HasComposerQuote));
        OnPropertyChanged(nameof(ComposerQuoteHeader));
    }

    partial void OnComposerQuoteAuthorChanged(string value) =>
        OnPropertyChanged(nameof(ComposerQuoteHeader));

    [RelayCommand(CanExecute = nameof(CanRepeatChatMessage))]
    private async Task RepeatChatMessageAsync(ChatMessageItemViewModel? item)
    {
        if (item is null || !item.CanRepeat)
        {
            return;
        }

        await SendMessageCoreAsync(item.RepeatContent!, clearDraftOnSuccess: false).ConfigureAwait(true);
    }

    private bool CanRepeatChatMessage(ChatMessageItemViewModel? item) =>
        IsChatModule
        && !IsSending
        && item is { CanRepeat: true };

    [RelayCommand(CanExecute = nameof(CanSendShortcutFeature))]
    private async Task SendShortcutFeatureAsync(ComposerFeatureItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        var text = ComposerShortcutMessages.Format(item.Id);
        if (text is null)
        {
            return;
        }

        await SendMessageCoreAsync(text, clearDraftOnSuccess: false).ConfigureAwait(true);
    }

    private bool CanSendShortcutFeature(ComposerFeatureItemViewModel? item) => item is not null && !IsSending;

    [RelayCommand(CanExecute = nameof(CanSendMessage))]
    private void ScheduleMessage()
    {
        var text = DraftMessage.Trim();
        if (text.Length == 0)
        {
            return;
        }

        var owner = Application.Current.MainWindow;
        var dialog = new ScheduleSendWindow(owner);
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var sendAt = dialog.SelectedSendTimeLocal;
        var task = new ScheduledChatMessage
        {
            SendAtLocal = sendAt,
            Text = text,
            IdempotencyKey = Guid.NewGuid().ToString("N"),
            ReplyToMessageId = HasComposerQuote ? ComposerQuoteMessageId : null,
        };

        lock (_scheduledSendLock)
        {
            _scheduledSends[Guid.NewGuid()] = task;
        }

        DraftMessage = string.Empty;
        ClearComposerQuote();
        SetTransientChatStatusLine($"已定于今天 {sendAt:HH:mm} 发送");
    }

    private async Task SendMessageCoreAsync(
        string text,
        bool clearDraftOnSuccess,
        string? idempotencyKey = null,
        string? replyToMessageId = null)
    {
        if (string.IsNullOrWhiteSpace(text) || !IsChatModule || IsSending)
        {
            return;
        }

        text = text.Trim();
        var replyId = string.IsNullOrWhiteSpace(replyToMessageId) ? null : replyToMessageId.Trim();
        var key = idempotencyKey ?? _pendingSendIdempotencyKey ?? Guid.NewGuid().ToString("N");
        if (replyId is null &&
            !string.IsNullOrWhiteSpace(_pendingSendReplyToMessageId) &&
            string.Equals(key, _pendingSendIdempotencyKey, StringComparison.Ordinal))
        {
            replyId = _pendingSendReplyToMessageId;
        }

        IsSending = true;
        var shouldRefreshAfterSend = false;

        try
        {
            ChatSendResult result;
            if (IsHallChatSession)
            {
                result = await _chatService.SendMessageAsync(text, key, replyToMessageId: replyId).ConfigureAwait(true);
            }
            else if (DmSessionKeys.TryParsePeerId(_activeSessionKey, out var peerId))
            {
                result = await _privateMessageService.SendMessageAsync(peerId, text, key).ConfigureAwait(true);
            }
            else
            {
                ChatStatusLine = "当前会话不支持发送。";
                return;
            }

            if (result.RequiresConfirmation)
            {
                if (clearDraftOnSuccess)
                {
                    _pendingSendIdempotencyKey = key;
                    _pendingSendReplyToMessageId = replyId;
                    ChatStatusLine = result.ErrorMessage ?? "内容需确认，请再次点击发送。";
                }
                else
                {
                    ChatStatusLine = result.ErrorMessage ?? "定时消息需确认，未能发送。";
                }

                return;
            }

            _pendingSendIdempotencyKey = null;
            _pendingSendReplyToMessageId = null;

            if (!result.IsSuccess)
            {
                ChatStatusLine = result.ErrorMessage ?? (clearDraftOnSuccess ? "发送失败。" : "定时发送失败。");
                return;
            }

            if (clearDraftOnSuccess)
            {
                DraftMessage = string.Empty;
                ComposerAttachmentPreview = null;
                ClearComposerQuote();
                ChatStatusLine = string.Empty;
            }

            shouldRefreshAfterSend = true;
        }
        finally
        {
            IsSending = false;
        }

        if (!shouldRefreshAfterSend)
        {
            return;
        }

        await PollActiveChatMessagesAsync(CancellationToken.None).ConfigureAwait(true);
        if (!IsHallChatSession)
        {
            await SyncConversationListAsync().ConfigureAwait(true);
        }
    }

    private bool CanSendMessage() =>
        IsChatModule
        && !IsSending
        && !IsComposerAttachmentUploading
        && !string.IsNullOrWhiteSpace(DraftMessage);

    partial void OnIsComposerAttachmentUploadingChanged(bool value) =>
        SendMessageCommand.NotifyCanExecuteChanged();

    partial void OnDraftMessageChanged(string value)
    {
        SendMessageCommand.NotifyCanExecuteChanged();
        ScheduleMessageCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(HasComposerText));
    }

    partial void OnIsSendingChanged(bool value)
    {
        SendMessageCommand.NotifyCanExecuteChanged();
        ScheduleMessageCommand.NotifyCanExecuteChanged();
        SendShortcutFeatureCommand.NotifyCanExecuteChanged();
        RepeatChatMessageCommand.NotifyCanExecuteChanged();
        QuoteChatMessageCommand.NotifyCanExecuteChanged();
        ComposerShortcutPanel.NotifyShortcutSendGateChanged();
        NotifyChatAuthorProfileActionsUi();
    }

    private void StartScheduledSendPolling()
    {
        _scheduledPollCts?.Cancel();
        _scheduledPollCts?.Dispose();
        _scheduledPollCts = new CancellationTokenSource();
        _ = RunScheduledSendPollLoopAsync(_scheduledPollCts.Token);
    }

    private async Task RunScheduledSendPollLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            await ProcessScheduledSendsAsync().ConfigureAwait(true);
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(true))
            {
                await ProcessScheduledSendsAsync().ConfigureAwait(true);
            }
        }
        catch (OperationCanceledException)
        {
            // 窗口关闭时正常结束。
        }
        catch (Exception ex)
        {
            ChatStatusLine = $"定时发送轮询中断：{ex.Message}";
        }
    }

    private async Task ProcessScheduledSendsAsync()
    {
        List<ScheduledChatMessage> due;
        lock (_scheduledSendLock)
        {
            var now = DateTime.Now;
            due = _scheduledSends
                .Where(pair => pair.Value.SendAtLocal <= now)
                .Select(pair => pair.Value)
                .ToList();

            foreach (var key in _scheduledSends.Where(pair => pair.Value.SendAtLocal <= now).Select(pair => pair.Key).ToList())
            {
                _scheduledSends.Remove(key);
            }
        }

        foreach (var item in due)
        {
            await SendMessageCoreAsync(
                    item.Text,
                    clearDraftOnSuccess: false,
                    idempotencyKey: item.IdempotencyKey,
                    replyToMessageId: item.ReplyToMessageId)
                .ConfigureAwait(true);
            SetTransientChatStatusLine($"已于 {item.SendAtLocal:HH:mm} 发送");
        }
    }

    private void StartChatReceivePolling()
    {
        _chatPollCts?.Cancel();
        _chatPollCts?.Dispose();
        _chatPollCts = new CancellationTokenSource();
        _ = RunChatReceiveLoopAsync(_chatPollCts.Token);
    }

    private void StartNotificationReceivePolling()
    {
        _notificationPollCts?.Cancel();
        _notificationPollCts?.Dispose();
        _notificationPollCts = new CancellationTokenSource();
        _ = RunNotificationReceiveLoopAsync(_notificationPollCts.Token);
    }

    private async Task RunChatReceiveLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timer = new PeriodicTimer(ChatPollInterval);
            var tick = 0;
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(true))
            {
                tick++;
                await PollActiveChatMessagesAsync(cancellationToken).ConfigureAwait(true);

                if (tick % 5 == 0)
                {
                    await SyncConversationListAsync(cancellationToken).ConfigureAwait(true);
                }

                if (IsHallChatSession && tick % 30 == 0)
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
            ChatStatusLine = $"聊天接收中断：{ex.Message}";
        }
    }

    private async Task RunNotificationReceiveLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timer = new PeriodicTimer(NotificationPollInterval);
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(true))
            {
                await SyncNotificationChannelsAsync(cancellationToken).ConfigureAwait(true);
                await SyncConversationListAsync(cancellationToken).ConfigureAwait(true);

                if (IsFeatureModule)
                {
                    await PollActiveNotificationChannelAsync(cancellationToken).ConfigureAwait(true);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 窗口关闭时正常结束。
        }
        catch (Exception ex)
        {
            if (IsFeatureModule)
            {
                ChatStatusLine = $"通知接收中断：{ex.Message}";
            }
        }
    }

    private async Task PollActiveChatMessagesAsync(CancellationToken cancellationToken)
    {
        if (!IsChatModule)
        {
            return;
        }

        if (IsHallChatSession)
        {
            await PollHallNewMessagesAsync(cancellationToken).ConfigureAwait(true);
            return;
        }

        if (DmSessionKeys.TryParsePeerId(_activeSessionKey, out var peerId))
        {
            await PollDmNewMessagesAsync(peerId, cancellationToken).ConfigureAwait(true);
        }
    }

    private async Task PollActiveNotificationChannelAsync(CancellationToken cancellationToken)
    {
        if (!NotificationSessionKeys.TryParseChannelKind(_activeSessionKey, out var channelKind))
        {
            return;
        }

        var def = NotificationChannelDefinition.TryGet(channelKind);
        if (def is null)
        {
            return;
        }

        var fetch = await _notificationService
            .GetNotificationsForChannelAsync(def, 1, PollMessageBatchSize, cancellationToken)
            .ConfigureAwait(true);

        if (!fetch.IsSuccess)
        {
            ChatStatusLine = $"拉取通知失败：{fetch.ErrorMessage}";
            return;
        }

        if (fetch.Items.Count == 0)
        {
            return;
        }

        var ordered = OrderNotificationsChronologically(fetch.Items);
        foreach (var notice in ordered)
        {
            var id = notice.EffectiveId;
            if (id.Length == 0)
            {
                id = Guid.NewGuid().ToString("N");
            }

            if (!_messageIds.Add(id))
            {
                continue;
            }

            var messageItem = NotificationPresentation.ToMessageItem(notice, def);
            ChatMessageLayout.ApplyContinuationLayout(messageItem, Messages.Count > 0 ? Messages[^1] : null);
            Messages.Add(messageItem);
            _newestMessageId = id;
        }

        TrimMessageBuffer();
        if (ordered.Count > 0)
        {
            ApplyNotificationTimeToSessionItem(
                _notificationSessionItems[channelKind],
                ordered[^1],
                channelKind);
        }
    }

    private async Task PollHallNewMessagesAsync(CancellationToken cancellationToken)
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

    private async Task PollDmNewMessagesAsync(string peerId, CancellationToken cancellationToken)
    {
        var fetch = await _privateMessageService
            .GetMessagesAsync(peerId, PollMessageBatchSize, afterMessageId: _newestMessageId, cancellationToken: cancellationToken)
            .ConfigureAwait(true);

        if (!fetch.IsSuccess)
        {
            ChatStatusLine = $"拉取私信失败：{fetch.ErrorMessage}";
            return;
        }

        if (fetch.Messages.Count == 0)
        {
            return;
        }

        var peer = ResolveDmPeerProfile(peerId);
        foreach (var message in fetch.Messages)
        {
            var id = message.Id;
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString("N");
            }

            if (!_messageIds.Add(id))
            {
                continue;
            }

            AppendPrivateMessageItem(message, peer, peerId);
            _newestMessageId = id;
        }

        TrimMessageBuffer();
        UpdateDmSessionPreview(peerId);

        var readKey = Guid.NewGuid().ToString("N");
        await _privateMessageService.MarkConversationReadAsync(peerId, readKey, cancellationToken).ConfigureAwait(true);
        await SyncConversationListAsync(cancellationToken).ConfigureAwait(true);
    }

    private async Task LoadActiveSessionAsync(int loadId)
    {
        if (loadId != _activeSessionLoadId)
        {
            return;
        }

        if (SessionModuleResolver.IsHall(_activeSessionKey))
        {
            await LoadChatRoomAsync(loadId).ConfigureAwait(true);
            return;
        }

        if (DmSessionKeys.TryParsePeerId(_activeSessionKey, out var peerId))
        {
            await LoadDirectMessageSessionAsync(peerId, loadId).ConfigureAwait(true);
            return;
        }

        if (NotificationSessionKeys.TryParseChannelKind(_activeSessionKey, out var channelKind))
        {
            await LoadNotificationSessionAsync(channelKind, loadId).ConfigureAwait(true);
        }
    }

    private async Task SyncNotificationChannelsAsync(CancellationToken cancellationToken = default)
    {
        var counts = await _notificationService.GetUnreadCountsAsync(cancellationToken).ConfigureAwait(true);

        foreach (var def in NotificationChannelDefinition.All)
        {
            if (!_notificationSessionItems.TryGetValue(def.Kind, out var item))
            {
                continue;
            }

            var peek = await _notificationService
                .GetNotificationsForChannelAsync(def, 1, 3, cancellationToken)
                .ConfigureAwait(true);

            var unread = counts is null
                ? item.UnreadCount
                : counts.ResolveForApiType(def.ApiType);
            if (counts is not null && unread == 0 && peek.IsSuccess)
            {
                unread = CountUnreadPeekItems(peek.Items);
            }

            item.UnreadCount = unread;

            if (peek.IsSuccess && peek.Items.Count > 0)
            {
                var latest = OrderNotificationsChronologically(peek.Items)[^1];
                var preview = def.Kind switch
                {
                    "commented" => NotificationPresentation.FormatArticleInteractionSessionPreview(latest, isAtMention: false),
                    "at" => NotificationPresentation.FormatArticleInteractionSessionPreview(latest, isAtMention: true),
                    "system" => NotificationPresentation.FormatSystemSessionPreview(latest),
                    "point" => NotificationPresentation.FormatPointSessionPreview(latest),
                    _ => latest.ResolvePrimaryText(),
                };
                item.Subtitle = preview;
                ApplyNotificationTimeToSessionItem(item, latest, def.Kind);
            }
            else if (unread > 0)
            {
                item.Subtitle = $"{unread} 条未读";
            }
            else if (string.IsNullOrWhiteSpace(item.Subtitle) || item.Subtitle.EndsWith("条未读", StringComparison.Ordinal))
            {
                item.Subtitle = "暂无通知";
            }
        }

        ReorderNotificationSessions();
        RefreshFeatureGroupUnread();
        if (counts is not null)
        {
            await UpdateDesktopAttentionFromNotificationCountsAsync(counts, cancellationToken).ConfigureAwait(true);
        }
    }

    private static int CountUnreadPeekItems(IReadOnlyList<NotificationItemDto> items)
    {
        var n = 0;
        foreach (var item in items)
        {
            if (item.HasRead == false)
            {
                n++;
            }
        }

        return n;
    }

    private void RefreshFeatureGroupUnread()
    {
        var group = FindSessionGroup(SessionGroupFeatures);
        var total = 0;
        foreach (var item in _notificationSessionItems.Values)
        {
            total += Math.Max(0, item.UnreadCount);
        }

        group.UnreadCount = total;
    }

    private void RefreshDirectGroupUnread()
    {
        var group = FindSessionGroup(SessionGroupDirect);
        var total = 0;
        foreach (var item in _dmSessionItems.Values)
        {
            total += Math.Max(0, item.UnreadCount);
        }

        group.UnreadCount = total;
    }

    private void ApplyNotificationTimeToSessionItem(
        SessionListItemViewModel item,
        NotificationItemDto latest,
        string channelKind)
    {
        var time = latest.ResolveCreatedAt();
        if (time is not null)
        {
            _notificationActivityAt[channelKind] = time;
            item.LastMessageTimeText = SessionListTimeFormat.FormatLastMessageTime(time);
        }
    }

    private static List<NotificationItemDto> OrderNotificationsChronologically(
        IReadOnlyList<NotificationItemDto> items)
    {
        return items
            .Select((item, index) => (item, index))
            .OrderBy(t => t.item.ResolveCreatedAt() ?? DateTimeOffset.MinValue.AddSeconds(t.index))
            .Select(t => t.item)
            .ToList();
    }

    private void ReorderNotificationSessions()
    {
        var featuresGroup = FindSessionGroup(SessionGroupFeatures);
        if (featuresGroup.Items.Count <= 1)
        {
            return;
        }

        var pinnedKeys = SessionGroups
            .First(g => string.Equals(g.Title, SessionGroupPinned, StringComparison.Ordinal))
            .Items
            .Select(i => i.SessionKey)
            .ToHashSet(StringComparer.Ordinal);

        var ordered = featuresGroup.Items
            .Where(i => !pinnedKeys.Contains(i.SessionKey))
            .OrderByDescending(i =>
            {
                if (!NotificationSessionKeys.TryParseChannelKind(i.SessionKey, out var kind))
                {
                    return DateTimeOffset.MinValue;
                }

                return _notificationActivityAt.TryGetValue(kind, out var at) && at is not null
                    ? at.Value
                    : DateTimeOffset.MinValue;
            })
            .ToList();

        featuresGroup.Items.Clear();
        foreach (var item in ordered)
        {
            featuresGroup.Items.Add(item);
        }
    }

    private async Task LoadNotificationSessionAsync(string channelKind, int loadId)
    {
        if (loadId != _activeSessionLoadId)
        {
            return;
        }

        var def = NotificationChannelDefinition.TryGet(channelKind);
        if (def is null)
        {
            ChatStatusLine = "未知通知频道。";
            return;
        }

        ChatStatusLine = string.Empty;

        var fetch = await _notificationService
            .GetAllNotificationsForChannelAsync(def, maxPages: 4, pageSize: 50, CancellationToken.None)
            .ConfigureAwait(true);

        Messages.Clear();
        _messageIds.Clear();
        _newestMessageId = null;

        if (loadId != _activeSessionLoadId)
        {
            return;
        }

        if (!fetch.IsSuccess)
        {
            ChatStatusLine = $"加载通知失败：{fetch.ErrorMessage}";
            return;
        }

        var ordered = OrderNotificationsChronologically(fetch.Items);

        foreach (var notice in ordered)
        {
            var id = notice.EffectiveId;
            if (id.Length == 0)
            {
                id = Guid.NewGuid().ToString("N");
            }
            if (!_messageIds.Add(id))
            {
                continue;
            }

            var messageItem = NotificationPresentation.ToMessageItem(notice, def);
            ChatMessageLayout.ApplyContinuationLayout(messageItem, Messages.Count > 0 ? Messages[^1] : null);
            Messages.Add(messageItem);
            _newestMessageId = id;
        }

        if (loadId != _activeSessionLoadId)
        {
            return;
        }

        if (Messages.Count == 0)
        {
            ChatStatusLine = "暂无通知。";
        }

        if (ordered.Count > 0)
        {
            ApplyNotificationTimeToSessionItem(
                _notificationSessionItems[channelKind],
                ordered[^1],
                channelKind);
        }

        if (loadId == _activeSessionLoadId)
        {
            var readKey = Guid.NewGuid().ToString("N");
            await _notificationService
                .MarkChannelReadAsync(def.ApiType, readKey, CancellationToken.None)
                .ConfigureAwait(true);
            await SyncNotificationChannelsAsync().ConfigureAwait(true);
            RefreshTaskbarAttentionOverlay();
        }
    }

    private async Task SyncConversationListAsync(CancellationToken cancellationToken = default)
    {
        var result = await _privateMessageService
            .GetConversationsAsync(1, 50, cancellationToken)
            .ConfigureAwait(true);

        if (!result.IsSuccess)
        {
            return;
        }

        foreach (var conversation in result.Conversations)
        {
            var peerId = conversation.EffectivePeerId;
            if (string.IsNullOrWhiteSpace(peerId))
            {
                continue;
            }

            if (conversation.EffectivePeer is { } peer)
            {
                _dmPeerProfiles[peerId] = peer;
            }

            if (!_dmSessionItems.TryGetValue(peerId, out var item))
            {
                var title = PrivateMessagePresentation.ResolvePeerTitle(conversation);
                var preview = PrivateMessagePresentation.ResolveConversationPreview(
                    conversation,
                    _currentUserId,
                    BuildSelfIdentityKeys());
                var subtitle = string.IsNullOrWhiteSpace(preview) ? "暂无消息" : preview;
                item = new SessionListItemViewModel(
                    DmSessionKeys.ForPeer(peerId),
                    SessionGroupDirect,
                    title,
                    subtitle);
                _dmSessionItems[peerId] = item;
                ApplyPersistedSessionListState(item);
            }

            ApplyConversationPreviewToSessionItem(item, conversation);
        }

        await EnrichMissingConversationPreviewsAsync(result.Conversations, cancellationToken).ConfigureAwait(true);

        ReorderDirectMessageSessions(result.Conversations);
        RefreshDirectGroupUnread();
        await UpdateDesktopAttentionFromConversationsAsync(result.Conversations, cancellationToken)
            .ConfigureAwait(true);
    }

    private void ReorderDirectMessageSessions(IReadOnlyList<PrivateConversationDto> conversations)
    {
        var directGroup = FindSessionGroup(SessionGroupDirect);
        if (directGroup.Items.Count <= 1)
        {
            return;
        }

        var pinnedKeys = SessionGroups
            .First(g => string.Equals(g.Title, SessionGroupPinned, StringComparison.Ordinal))
            .Items
            .Select(i => i.SessionKey)
            .ToHashSet(StringComparer.Ordinal);

        var orderedPeers = conversations
            .Select(c => c.EffectivePeerId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .ToList();

        var dmItems = directGroup.Items
            .Where(i => !pinnedKeys.Contains(i.SessionKey))
            .OrderBy(i =>
            {
                var index = DmSessionKeys.TryParsePeerId(i.SessionKey, out var pid)
                    ? orderedPeers.FindIndex(p => string.Equals(p, pid, StringComparison.Ordinal))
                    : -1;
                return index < 0 ? int.MaxValue : index;
            })
            .ToList();

        directGroup.Items.Clear();
        foreach (var item in dmItems)
        {
            directGroup.Items.Add(item);
        }

    }

    private async Task EnrichMissingConversationPreviewsAsync(
        IReadOnlyList<PrivateConversationDto> conversations,
        CancellationToken cancellationToken)
    {
        var enriched = 0;
        foreach (var conversation in conversations)
        {
            if (enriched >= 6)
            {
                break;
            }

            var peerId = conversation.EffectivePeerId;
            if (string.IsNullOrWhiteSpace(peerId))
            {
                continue;
            }

            var preview = PrivateMessagePresentation.ResolveConversationPreview(
                conversation,
                _currentUserId,
                BuildSelfIdentityKeys());
            if (!string.IsNullOrWhiteSpace(preview))
            {
                continue;
            }

            var detail = await _privateMessageService
                .GetConversationAsync(peerId, cancellationToken)
                .ConfigureAwait(true);
            if (detail is null)
            {
                continue;
            }

            if (detail.EffectivePeer is { } peer)
            {
                _dmPeerProfiles[peerId] = peer;
            }

            if (_dmSessionItems.TryGetValue(peerId, out var item))
            {
                ApplyConversationPreviewToSessionItem(item, detail);
            }

            enriched++;
        }
    }

    private void ApplyConversationPreviewToSessionItem(
        SessionListItemViewModel item,
        PrivateConversationDto conversation)
    {
        var preview = PrivateMessagePresentation.ResolveConversationPreview(
            conversation,
            _currentUserId,
            BuildSelfIdentityKeys());
        item.UnreadCount = Math.Max(0, conversation.UnreadCount);
        if (!string.IsNullOrWhiteSpace(preview))
        {
            item.Subtitle = preview.Trim();
        }

        var latest = conversation.EffectiveLatest;
        var sentAt = latest?.SentAt;
        var time = SessionListTimeFormat.FromApiSentAt(sentAt);
        if (time is null && latest is not null && latest.CreatedAt > 0)
        {
            time = SessionListTimeFormat.FromApiCreatedAt(latest.CreatedAt);
        }

        if (time is not null)
        {
            item.LastMessageTimeText = SessionListTimeFormat.FormatLastMessageTime(time);
        }
    }

    private async Task LoadDirectMessageSessionAsync(string peerId, int loadId)
    {
        if (loadId != _activeSessionLoadId)
        {
            return;
        }

        ChatStatusLine = string.Empty;

        try
        {
            var fetch = await _privateMessageService
                .GetMessagesAsync(peerId, InitialMessageCount, cancellationToken: CancellationToken.None)
                .ConfigureAwait(true);

            Messages.Clear();
            _messageIds.Clear();
            _newestMessageId = null;

            if (loadId != _activeSessionLoadId)
            {
                return;
            }

            if (!fetch.IsSuccess)
            {
                ChatStatusLine = $"加载私信失败：{fetch.ErrorMessage}";
                return;
            }

            var peer = ResolveDmPeerProfile(peerId);
            foreach (var message in fetch.Messages)
            {
                var id = message.Id;
                if (string.IsNullOrEmpty(id))
                {
                    id = Guid.NewGuid().ToString("N");
                }

                if (!_messageIds.Add(id))
                {
                    continue;
                }

                AppendPrivateMessageItem(message, peer, peerId);
                _newestMessageId = id;
            }

            if (loadId != _activeSessionLoadId)
            {
                return;
            }

            if (Messages.Count == 0)
            {
                ChatStatusLine = fetch.Messages.Count == 0 ? "暂无消息，发送一条开始聊天。" : string.Empty;
            }

            UpdateDmSessionPreview(peerId);

            if (Messages.Count > 0)
            {
                var readKey = Guid.NewGuid().ToString("N");
                await _privateMessageService
                    .MarkConversationReadAsync(peerId, readKey, CancellationToken.None)
                    .ConfigureAwait(true);
                await SyncConversationListAsync().ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            if (loadId == _activeSessionLoadId)
            {
                ChatStatusLine = $"加载失败：{ex.Message}";
            }
        }
    }

    private ChatUserBriefDto? ResolveDmPeerProfile(string peerId) =>
        _dmPeerProfiles.TryGetValue(peerId, out var peer) ? peer : null;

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

    private async Task LoadChatRoomAsync(int? loadId = null)
    {
        if (loadId is not null && loadId.Value != _activeSessionLoadId)
        {
            return;
        }

        if (loadId is null && IsChatLoading)
        {
            return;
        }

        var manageLoadingFlag = loadId is null;
        if (manageLoadingFlag)
        {
            IsChatLoading = true;
        }

        ChatStatusLine = string.Empty;

        try
        {
            var snapshot = await _chatService.LoadRoomSnapshotAsync(InitialMessageCount).ConfigureAwait(true);

            if (loadId is not null && loadId.Value != _activeSessionLoadId)
            {
                return;
            }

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
            if (loadId is null || loadId.Value == _activeSessionLoadId)
            {
                ChatStatusLine = $"加载失败：{ex.Message}";
            }
        }
        finally
        {
            if (manageLoadingFlag)
            {
                IsChatLoading = false;
            }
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

    private void UpdateDmSessionPreview(string peerId)
    {
        if (!_dmSessionItems.TryGetValue(peerId, out var item))
        {
            return;
        }

        if (Messages.Count == 0)
        {
            item.Subtitle = "暂无消息";
            item.LastMessageTimeText = string.Empty;
            return;
        }

        var last = Messages[^1];
        item.Subtitle = last.DisplayText;
        item.LastMessageTimeText = SessionListTimeFormat.FormatLastMessageTime(last.CreatedAt);
    }

    private void AppendPrivateMessageItem(
        PrivateMessageDto message,
        ChatUserBriefDto? peerProfile,
        string peerId)
    {
        ChatMessageItemViewModel item;
        try
        {
            item = PrivateMessagePresentation.ToItemViewModel(
                message,
                peerProfile,
                BuildSelfIdentityKeys(),
                _currentUserId,
                peerId);
        }
        catch
        {
            var dto = PrivateMessagePresentation.ToChatMessageDto(
                message,
                peerProfile,
                BuildSelfIdentityKeys(),
                _currentUserId);
            var isOutgoing = PrivateMessageText.IsFromSelf(
                message,
                _currentUserId,
                peerId,
                BuildSelfIdentityKeys());
            item = ChatMessagePresentation.FromDto(dto, BuildSelfIdentityKeys(), isOutgoing);
        }

        ChatMessageLayout.ApplyContinuationLayout(item, Messages.Count > 0 ? Messages[^1] : null);
        Messages.Add(item);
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

    private async Task UpdateDesktopAttentionFromConversationsAsync(
        IReadOnlyList<PrivateConversationDto> conversations,
        CancellationToken cancellationToken)
    {
        var dmTotal = 0;
        foreach (var conversation in conversations)
        {
            dmTotal += Math.Max(0, conversation.UnreadCount);
        }

        var globalUnread = await _privateMessageService.GetUnreadCountAsync(cancellationToken).ConfigureAwait(true);
        if (globalUnread is int global && global > dmTotal)
        {
            dmTotal = global;
        }

        await ApplyAttentionCountChangesAsync(dmUnreadTotal: dmTotal, systemUnread: null).ConfigureAwait(true);
    }

    private async Task UpdateDesktopAttentionFromNotificationCountsAsync(
        NotificationUnreadCountData counts,
        CancellationToken cancellationToken)
    {
        var systemUnread = counts.ResolveForApiType(DesktopAttentionPolicy.SystemNotificationApiType);
        if (systemUnread == 0
            && _notificationSessionItems.TryGetValue("system", out var systemItem))
        {
            systemUnread = Math.Max(0, systemItem.UnreadCount);
        }

        await ApplyAttentionCountChangesAsync(dmUnreadTotal: null, systemUnread: systemUnread).ConfigureAwait(true);
    }

    private async Task ApplyAttentionCountChangesAsync(int? dmUnreadTotal, int? systemUnread)
    {
        await _attentionSync.WaitAsync().ConfigureAwait(true);
        try
        {
            var previousDm = _previousDmUnreadForFlash;
            var previousSystem = _previousSystemUnreadForFlash;

            if (dmUnreadTotal is int dm)
            {
                _trackedDmUnreadTotal = dm;
            }

            if (systemUnread is int system)
            {
                _trackedSystemUnread = system;
            }

            var currentDm = _trackedDmUnreadTotal;
            var currentSystem = _trackedSystemUnread;
            RefreshTaskbarAttentionOverlay();

            var dmJustBaselined = false;
            var systemJustBaselined = false;
            if (dmUnreadTotal is not null && !_dmAttentionBaselineReady)
            {
                _previousDmUnreadForFlash = currentDm;
                _dmAttentionBaselineReady = true;
                dmJustBaselined = true;
            }

            if (systemUnread is not null && !_systemAttentionBaselineReady)
            {
                _previousSystemUnreadForFlash = currentSystem;
                _systemAttentionBaselineReady = true;
                systemJustBaselined = true;
            }

            _attentionBaselineReady = _dmAttentionBaselineReady && _systemAttentionBaselineReady;

            var dmIncreased = !dmJustBaselined
                              && dmUnreadTotal is not null
                              && DesktopAttentionPolicy.ShouldFlashForDmUnread(previousDm, currentDm);
            var systemIncreased = !systemJustBaselined
                                  && systemUnread is not null
                                  && DesktopAttentionPolicy.ShouldFlashForSystemUnread(previousSystem, currentSystem);

            if (dmUnreadTotal is not null)
            {
                _previousDmUnreadForFlash = currentDm;
            }

            if (systemUnread is not null)
            {
                _previousSystemUnreadForFlash = currentSystem;
            }

            if (currentDm + currentSystem <= 0)
            {
                TaskbarAttentionCleared?.Invoke();
                return;
            }

            if ((dmIncreased || systemIncreased)
                && DesktopAttentionPolicy.ShouldFlashTaskbar(_isMainWindowActive, _isMainWindowMinimized))
            {
                TaskbarAttentionRequested?.Invoke();
            }
        }
        finally
        {
            _attentionSync.Release();
        }
    }

    private void RefreshTaskbarAttentionOverlay() =>
        TaskbarAttentionUnreadCount = _trackedDmUnreadTotal + _trackedSystemUnread;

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
                segments: new[] { new ChatMessageSegment { Kind = ChatMessageSegmentKind.Plain, Text = raw } },
                repeatContent: raw);
        }
    }

    private void UpdateTopicLine()
    {
        var topic = string.IsNullOrWhiteSpace(_lastTopicText) ? "(暂无话题)" : _lastTopicText;
        ChatTopicLine = $"话题：{topic}";
        ChatOnlineVisibleCount = _onlineVisibleTotal;
        OnPropertyChanged(nameof(HallTopicText));
        HallSettingsPanel.ApplyRoomHeader(ChatHeaderLine, HallTopicText, _onlineVisibleTotal);
    }

    [RelayCommand]
    private async Task SendHallRedPacketAsync()
    {
        if (!IsHallChatSession)
        {
            ChatStatusLine = "红包只能在大厅发送。";
            return;
        }

        if (IsSending)
        {
            return;
        }

        var owner = Application.Current.MainWindow;
        SendRedPacketWindow dialog;
        try
        {
            dialog = new SendRedPacketWindow(
                owner,
                _chatService,
                _userService,
                _currentUserId,
                _authSession.LoginUserName,
                BuildHallNicknameHints());
        }
        catch (Exception ex)
        {
            ChatStatusLine = $"打开发红包窗口失败：{ex.Message}";
            return;
        }

        if (dialog.ShowDialog() != true || dialog.ResultRequest is null)
        {
            return;
        }

        IsSending = true;
        try
        {
            var key = Guid.NewGuid().ToString("N");
            var result = await _redPacketService.CreateAsync(dialog.ResultRequest, key).ConfigureAwait(true);
            if (!result.IsSuccess)
            {
                ChatStatusLine = result.ErrorMessage ?? "发送红包失败。";
                return;
            }

            ChatStatusLine = string.Empty;
            await PollActiveChatMessagesAsync(CancellationToken.None).ConfigureAwait(true);
            await RefreshUserProfileCardAsync().ConfigureAwait(true);
        }
        finally
        {
            IsSending = false;
        }
    }

    private IReadOnlyDictionary<string, string> BuildHallNicknameHints()
    {
        var hints = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var message in Messages)
        {
            var login = message.AuthorLoginName?.Trim();
            if (string.IsNullOrEmpty(login))
            {
                login = message.AuthorAccountKey?.Trim();
            }

            var display = message.AuthorName?.Trim();
            if (string.IsNullOrEmpty(login) ||
                string.IsNullOrEmpty(display) ||
                string.Equals(display, login, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            hints[login] = display;
        }

        return hints;
    }

    [RelayCommand]
    private async Task OpenHallRedPacketAsync(ChatMessageItemViewModel? item)
    {
        if (item is null || !item.IsRedPacketKind || !IsHallChatSession)
        {
            return;
        }

        var claimedThisSession = false;
        RedPacketClaimResultData? claimResult = null;
        if (ShouldClaimOnCardClick(item))
        {
            if (!_claimingRedPacketIds.Add(item.MessageId))
            {
                return;
            }

            try
            {
                var key = Guid.NewGuid().ToString("N");
                var needsRisk = RedPacketRules.RequiresRiskAcceptance(item.RedPacketType);
                var claim = await _redPacketService
                    .ClaimAsync(item.MessageId, needsRisk, key)
                    .ConfigureAwait(true);
                if (!claim.IsSuccess)
                {
                    ChatStatusLine = claim.ErrorMessage ?? "领取红包失败。";
                }
                else
                {
                    claimedThisSession = true;
                    claimResult = claim.Data;
                    item.MarkRedPacketClaimed();
                }
            }
            catch (Exception ex)
            {
                ChatStatusLine = $"领取红包失败：{ex.Message}";
            }
            finally
            {
                _claimingRedPacketIds.Remove(item.MessageId);
            }
        }

        var owner = Application.Current.MainWindow;
        var dialog = new OpenRedPacketWindow(owner, _redPacketService, item.MessageId, item.IsOutgoing, claimResult);
        dialog.ShowDialog();
        if (dialog.LatestDetail is not null)
        {
            item.ApplyRedPacketDetail(dialog.LatestDetail);
        }
        else if (claimedThisSession)
        {
            item.MarkRedPacketClaimed();
        }

        if (claimedThisSession)
        {
            await RefreshUserProfileCardAsync().ConfigureAwait(true);
        }
    }

    private static bool ShouldClaimOnCardClick(ChatMessageItemViewModel item) =>
        !item.IsRockPaperScissorsPacket &&
        !item.RedPacketClaimedBySelf &&
        !item.RedPacketFinished;

    public async Task ClaimHallRockPaperScissorsAsync(ChatMessageItemViewModel? item, int gesture)
    {
        if (item is null ||
            !item.IsRedPacketKind ||
            !item.ShowRockPaperScissorsGestures ||
            !IsHallChatSession ||
            !RedPacketRules.IsValidGesture(gesture))
        {
            return;
        }

        if (!_claimingRedPacketIds.Add(item.MessageId))
        {
            return;
        }

        RedPacketClaimResultData? claimResult = null;
        try
        {
            var key = Guid.NewGuid().ToString("N");
            var claim = await _redPacketService
                .ClaimAsync(item.MessageId, riskAccepted: true, key, gesture)
                .ConfigureAwait(true);
            if (!claim.IsSuccess)
            {
                ChatStatusLine = claim.ErrorMessage ?? "猜拳领取失败。";
            }
            else
            {
                claimResult = claim.Data;
                item.MarkRedPacketClaimed();
            }

            var owner = Application.Current.MainWindow;
            var dialog = new OpenRedPacketWindow(
                owner,
                _redPacketService,
                item.MessageId,
                item.IsOutgoing,
                claimResult);
            dialog.ShowDialog();
            if (dialog.LatestDetail is not null)
            {
                item.ApplyRedPacketDetail(dialog.LatestDetail);
            }

            if (claim.IsSuccess)
            {
                await RefreshUserProfileCardAsync().ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            ChatStatusLine = $"猜拳领取失败：{ex.Message}";
        }
        finally
        {
            _claimingRedPacketIds.Remove(item.MessageId);
        }
    }

}