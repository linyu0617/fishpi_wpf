using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FishPi.Desktop.Services.Chat;
using FishPi.Desktop.Services.User;

namespace FishPi.Desktop.ViewModels;

public partial class HallSettingsPanelViewModel : ObservableObject
{
    private const int PreviewMemberCount = 14;

    private readonly IFishPiChatService _chatService;
    private readonly IFishPiUserService _userService;
    private readonly List<HallSettingsMemberViewModel> _allMembers = [];
    private readonly Dictionary<string, string> _nicknameByUserName = new(StringComparer.OrdinalIgnoreCase);
    private int _loadGeneration;

    public HallSettingsPanelViewModel(IFishPiChatService chatService, IFishPiUserService userService)
    {
        _chatService = chatService;
        _userService = userService;
    }

    public ObservableCollection<HallSettingsMemberViewModel> VisibleMembers { get; } = [];

    [ObservableProperty]
    private string _roomName = "摸鱼派 · 大厅";

    [ObservableProperty]
    private string _topicText = "暂无话题";

    [ObservableProperty]
    private int _onlineCount;

    [ObservableProperty]
    private string _memberSearchText = string.Empty;

    [ObservableProperty]
    private bool _isMemberSearchOpen;

    [ObservableProperty]
    private bool _showAllMembers;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string OnlineCountText => OnlineCount.ToString();

    public string MemberSummaryText => $"查看全部在线成员 ({OnlineCount})";

    public string ShowAllMembersText => ShowAllMembers ? "收起成员列表" : MemberSummaryText;

    public bool CanShowAllMembers =>
        string.IsNullOrWhiteSpace(MemberSearchText) && _allMembers.Count > PreviewMemberCount;

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));

    partial void OnOnlineCountChanged(int value)
    {
        OnPropertyChanged(nameof(OnlineCountText));
        OnPropertyChanged(nameof(MemberSummaryText));
        OnPropertyChanged(nameof(ShowAllMembersText));
    }

    partial void OnMemberSearchTextChanged(string value) => RefreshVisibleMembers();

    partial void OnShowAllMembersChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowAllMembersText));
        RefreshVisibleMembers();
    }

    public void ApplyRoomHeader(string? roomName, string? topicText, int onlineCount)
    {
        RoomName = string.IsNullOrWhiteSpace(roomName) ? "摸鱼派 · 大厅" : roomName.Trim();
        TopicText = string.IsNullOrWhiteSpace(topicText) ? "暂无话题" : topicText.Trim();
        if (onlineCount > 0)
        {
            OnlineCount = onlineCount;
        }
    }

    public void ApplyChatNicknameHints(IEnumerable<ChatMessageItemViewModel> messages)
    {
        foreach (var message in messages)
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

            _nicknameByUserName[login] = display;
        }

        ApplyHintsToMembers();
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsLoading)
        {
            return;
        }

        var generation = ++_loadGeneration;
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            var users = await _chatService.GetOnlineUsersAsync().ConfigureAwait(true);
            if (generation != _loadGeneration)
            {
                return;
            }

            _allMembers.Clear();
            foreach (var user in users)
            {
                if (string.IsNullOrWhiteSpace(user.UserName))
                {
                    continue;
                }

                _nicknameByUserName.TryGetValue(user.UserName.Trim(), out var hint);
                _allMembers.Add(new HallSettingsMemberViewModel(user, hint));
            }

            OnlineCount = _allMembers.Count;
            ShowAllMembers = false;
            RefreshVisibleMembers();
            OnPropertyChanged(nameof(CanShowAllMembers));
            await FillMissingNicknamesAsync(generation).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            if (generation == _loadGeneration)
            {
                ErrorMessage = ex.Message;
                VisibleMembers.Clear();
            }
        }
        finally
        {
            if (generation == _loadGeneration)
            {
                IsLoading = false;
            }
        }
    }

    [RelayCommand]
    private void ToggleMemberSearch()
    {
        IsMemberSearchOpen = !IsMemberSearchOpen;
        if (!IsMemberSearchOpen)
        {
            MemberSearchText = string.Empty;
        }
    }

    [RelayCommand]
    private void ToggleShowAllMembers()
    {
        if (!CanShowAllMembers && !ShowAllMembers)
        {
            return;
        }

        ShowAllMembers = !ShowAllMembers;
    }

    private async Task FillMissingNicknamesAsync(int generation)
    {
        var pending = _allMembers.Where(member => !member.HasDistinctNickname).ToList();
        if (pending.Count == 0)
        {
            return;
        }

        using var gate = new SemaphoreSlim(4);
        var tasks = pending.Select(async member =>
        {
            await gate.WaitAsync().ConfigureAwait(true);
            try
            {
                if (generation != _loadGeneration)
                {
                    return;
                }

                var profile = await _userService.GetPublicUserAsync(member.UserName).ConfigureAwait(true);
                if (generation != _loadGeneration)
                {
                    return;
                }

                var nickname = profile?.UserNickname?.Trim();
                if (string.IsNullOrWhiteSpace(nickname) ||
                    string.Equals(nickname, member.UserName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                _nicknameByUserName[member.UserName] = nickname;
                member.ApplyNickname(nickname);
            }
            catch
            {
                // 单个资料失败时继续显示已有名称。
            }
            finally
            {
                gate.Release();
            }
        });

        await Task.WhenAll(tasks).ConfigureAwait(true);
        if (generation == _loadGeneration && !string.IsNullOrWhiteSpace(MemberSearchText))
        {
            RefreshVisibleMembers();
        }
    }

    private void ApplyHintsToMembers()
    {
        var changed = false;
        foreach (var member in _allMembers)
        {
            if (member.HasDistinctNickname)
            {
                continue;
            }

            if (!_nicknameByUserName.TryGetValue(member.UserName, out var nickname))
            {
                continue;
            }

            member.ApplyNickname(nickname);
            changed = true;
        }

        if (changed && !string.IsNullOrWhiteSpace(MemberSearchText))
        {
            RefreshVisibleMembers();
        }
    }

    private void RefreshVisibleMembers()
    {
        IEnumerable<HallSettingsMemberViewModel> query = _allMembers;
        if (!string.IsNullOrWhiteSpace(MemberSearchText))
        {
            query = query.Where(member => member.Matches(MemberSearchText.Trim()));
        }
        else if (!ShowAllMembers)
        {
            query = query.Take(PreviewMemberCount);
        }

        VisibleMembers.Clear();
        foreach (var member in query)
        {
            VisibleMembers.Add(member);
        }

        OnPropertyChanged(nameof(CanShowAllMembers));
        OnPropertyChanged(nameof(ShowAllMembersText));
    }
}
