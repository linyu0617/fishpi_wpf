using FishPi.Desktop.Helpers;

namespace FishPi.Desktop.ViewModels;

public sealed class ComposerMentionItemViewModel
{
    public ComposerMentionItemViewModel(
        string userName,
        string? nickname,
        string? avatarUrl)
    {
        UserName = userName;
        Nickname = NormalizeNickname(nickname, userName);
        AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl.Trim();
        AvatarInitial = NavProfileDisplay.GetAvatarInitial(
            string.IsNullOrWhiteSpace(Nickname) ? userName : Nickname);
    }

    public string UserName { get; }

    public string? Nickname { get; }

    public string? AvatarUrl { get; }

    public string AvatarInitial { get; }

    public bool ShowsNickname =>
        !string.IsNullOrWhiteSpace(Nickname)
        && !string.Equals(Nickname, UserName, StringComparison.OrdinalIgnoreCase);

    public string PrimaryLabel => ShowsNickname ? Nickname! : UserName;

    public string? SecondaryLabel => ShowsNickname ? $"({UserName})" : null;

    public bool MatchesQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var q = query.Trim();
        if (UserName.Contains(q, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (ShowsNickname && Nickname!.Contains(q, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private static string? NormalizeNickname(string? nickname, string userName)
    {
        var nick = nickname?.Trim();
        if (string.IsNullOrEmpty(nick))
        {
            return null;
        }

        return string.Equals(nick, userName, StringComparison.OrdinalIgnoreCase) ? null : nick;
    }
}