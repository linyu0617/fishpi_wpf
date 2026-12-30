using CommunityToolkit.Mvvm.ComponentModel;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.ViewModels;

public sealed partial class HallSettingsMemberViewModel : ObservableObject
{
    public HallSettingsMemberViewModel(ChatUserBriefDto dto, string? nicknameHint = null)
    {
        UserName = dto.UserName?.Trim() ?? string.Empty;
        ApplyNickname(FirstNonEmpty(dto.EffectiveNickname, nicknameHint));
    }

    public string UserName { get; }

    [ObservableProperty]
    private string _displayName = string.Empty;

    [ObservableProperty]
    private string _listLabel = string.Empty;

    [ObservableProperty]
    private string _avatarInitial = string.Empty;

    public bool HasDistinctNickname =>
        !string.IsNullOrWhiteSpace(UserName) &&
        !string.Equals(DisplayName, UserName, StringComparison.OrdinalIgnoreCase);

    public void ApplyNickname(string? nickname)
    {
        var nick = nickname?.Trim();
        DisplayName = string.IsNullOrWhiteSpace(nick) ? UserName : nick;
        ListLabel = string.IsNullOrWhiteSpace(UserName) ||
                    string.Equals(DisplayName, UserName, StringComparison.OrdinalIgnoreCase)
            ? DisplayName
            : $"{DisplayName}({UserName})";
        AvatarInitial = NavProfileDisplay.GetAvatarInitial(DisplayName);
    }

    public bool Matches(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        return ListLabel.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               UserName.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }
}
