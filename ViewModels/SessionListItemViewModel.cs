using CommunityToolkit.Mvvm.ComponentModel;
using FishPi.Desktop.Helpers;

namespace FishPi.Desktop.ViewModels;

public partial class SessionListItemViewModel : ObservableObject
{
    public SessionListItemViewModel(
        string sessionKey,
        string homeGroupTitle,
        string defaultTitle,
        string subtitle,
        bool isSelected = false)
    {
        SessionKey = sessionKey;
        HomeGroupTitle = homeGroupTitle;
        DefaultTitle = defaultTitle;
        _title = defaultTitle;
        _subtitle = subtitle;
        _avatarText = NavProfileDisplay.GetAvatarInitial(defaultTitle);
        IsSelected = isSelected;
    }

    /// <summary>稳定会话 id，后续私聊等沿用。</summary>
    public string SessionKey { get; }

    /// <summary>未置顶时所在分组标题（如「群聊」「单聊」）。</summary>
    public string HomeGroupTitle { get; }

    public string DefaultTitle { get; }

    public string? CustomTitle { get; private set; }

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private string _subtitle;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isPinned;

    [ObservableProperty]
    private string _lastMessageTimeText = string.Empty;

    public string PinMenuLabel => IsPinned ? "取消置顶" : "置顶";

    [ObservableProperty]
    private string _avatarText;

    public void ApplyCustomTitle(string? customTitle)
    {
        var trimmed = string.IsNullOrWhiteSpace(customTitle) ? null : customTitle.Trim();
        if (trimmed is not null && string.Equals(trimmed, DefaultTitle, StringComparison.Ordinal))
        {
            trimmed = null;
        }

        CustomTitle = trimmed;
        Title = trimmed ?? DefaultTitle;
    }

    partial void OnIsPinnedChanged(bool value) => OnPropertyChanged(nameof(PinMenuLabel));

    partial void OnTitleChanged(string value) =>
        AvatarText = NavProfileDisplay.GetAvatarInitial(value);
}