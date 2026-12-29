using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FishPi.Desktop.Models.Auth;
using FishPi.Desktop.Services.Chat;

namespace FishPi.Desktop.ViewModels;

public partial class ComposerMentionPanelViewModel : ObservableObject
{
    private readonly IFishPiChatService _chatService;
    private readonly AuthSession _authSession;
    private readonly List<ComposerMentionItemViewModel> _onlineUsers = new();
    private readonly Dictionary<string, string> _nicknameByUserName = new(StringComparer.OrdinalIgnoreCase);
    private string _prefix = string.Empty;
    private CancellationTokenSource? _loadCts;

    public ComposerMentionPanelViewModel(IFishPiChatService chatService, AuthSession authSession)
    {
        _chatService = chatService;
        _authSession = authSession;
    }

    public ObservableCollection<ComposerMentionItemViewModel> VisibleUsers { get; } = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    [ObservableProperty]
    private string _statusLine = "聊天室在线成员";

    public event Action<string>? MentionPicked;

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));

    public void SetPrefix(string prefix)
    {
        _prefix = prefix ?? string.Empty;
        ApplyFilter();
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

            if (string.IsNullOrEmpty(login))
            {
                continue;
            }

            var display = message.AuthorName?.Trim();
            if (string.IsNullOrEmpty(display)
                || string.Equals(display, login, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            _nicknameByUserName[login] = display;
        }

        RebuildOnlineItemsFromHints();
        ApplyFilter();
    }

    public void CancelPendingLoad()
    {
        _loadCts?.Cancel();
        _loadCts = null;
    }

    [RelayCommand]
    private void Pick(ComposerMentionItemViewModel? item)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.UserName))
        {
            return;
        }

        MentionPicked?.Invoke(item.UserName);
    }

    public async Task EnsureLoadedAsync()
    {
        CancelPendingLoad();
        var cts = new CancellationTokenSource();
        _loadCts = cts;
        var token = cts.Token;

        IsLoading = true;
        ErrorMessage = null;
        StatusLine = "正在加载在线成员…";

        try
        {
            var users = await _chatService.GetOnlineUsersAsync(token).ConfigureAwait(true);
            if (token.IsCancellationRequested)
            {
                return;
            }

            _onlineUsers.Clear();
            var self = _authSession.LoginUserName?.Trim();
            foreach (var row in users)
            {
                var name = row.UserName?.Trim();
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(self)
                    && string.Equals(name, self, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var nickname = row.UserNickname?.Trim();
                if (string.IsNullOrEmpty(nickname))
                {
                    _nicknameByUserName.TryGetValue(name, out nickname);
                }

                _onlineUsers.Add(new ComposerMentionItemViewModel(name, nickname, row.UserAvatarURL));
            }

            ApplyFilter();
            StatusLine = _onlineUsers.Count == 0
                ? "当前没有可 @ 的在线成员"
                : $"在线成员（{_onlineUsers.Count}）";
        }
        catch (OperationCanceledException)
        {
            // ignored
        }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested)
            {
                ErrorMessage = ex.Message;
                StatusLine = "加载失败";
                VisibleUsers.Clear();
            }
        }
        finally
        {
            if (ReferenceEquals(_loadCts, cts))
            {
                _loadCts = null;
                IsLoading = false;
            }
        }
    }

    private void RebuildOnlineItemsFromHints()
    {
        for (var i = 0; i < _onlineUsers.Count; i++)
        {
            var old = _onlineUsers[i];
            _nicknameByUserName.TryGetValue(old.UserName, out var nickname);
            _onlineUsers[i] = new ComposerMentionItemViewModel(old.UserName, nickname, old.AvatarUrl);
        }
    }

    private void ApplyFilter()
    {
        VisibleUsers.Clear();
        foreach (var user in _onlineUsers)
        {
            if (user.MatchesQuery(_prefix))
            {
                VisibleUsers.Add(user);
            }
        }

        if (!IsLoading && string.IsNullOrWhiteSpace(ErrorMessage))
        {
            StatusLine = VisibleUsers.Count == 0
                ? (_onlineUsers.Count == 0 ? "当前没有可 @ 的在线成员" : "没有匹配的成员，可换昵称或用户名试试")
                : _prefix.Length == 0
                    ? $"在线成员（{VisibleUsers.Count}）"
                    : $"匹配「{_prefix}」（{VisibleUsers.Count}）";
        }
    }
}