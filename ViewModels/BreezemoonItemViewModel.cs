using CommunityToolkit.Mvvm.ComponentModel;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Breezemoon;

namespace FishPi.Desktop.ViewModels;

public sealed partial class BreezemoonItemViewModel : ObservableObject
{
    public BreezemoonItemViewModel(BreezemoonDto dto)
    {
        Id = dto.EffectiveId;
        UserName = dto.EffectiveUserName;
        Content = BreezemoonPresentation.ToPlainText(dto.EffectiveContent);
        TimeText = dto.EffectiveTimeText;
        City = dto.City?.Trim() ?? string.Empty;
        QuoteMarkdown = BreezemoonPresentation.BuildQuoteMarkdown(dto);
        ApplyNickname(dto.EffectiveNickname);
    }

    public string Id { get; }

    public string UserName { get; }

    public string Content { get; }

    public string TimeText { get; }

    public string City { get; }

    public string QuoteMarkdown { get; }

    public bool HasCity => !string.IsNullOrWhiteSpace(City);

    public bool HasDistinctNickname =>
        !string.IsNullOrWhiteSpace(UserName) &&
        !string.Equals(DisplayName, UserName, StringComparison.OrdinalIgnoreCase);

    [ObservableProperty]
    private string _displayName = string.Empty;

    [ObservableProperty]
    private string _authorLabel = string.Empty;

    [ObservableProperty]
    private string _avatarInitial = string.Empty;

    public void ApplyNickname(string? nickname)
    {
        var nick = nickname?.Trim();
        if (string.IsNullOrWhiteSpace(UserName))
        {
            DisplayName = string.IsNullOrWhiteSpace(nick) ? "匿名" : nick;
            AuthorLabel = DisplayName;
        }
        else
        {
            DisplayName = string.IsNullOrWhiteSpace(nick) ? UserName : nick;
            AuthorLabel = string.Equals(DisplayName, UserName, StringComparison.OrdinalIgnoreCase)
                ? UserName
                : $"{DisplayName}({UserName})";
        }

        AvatarInitial = NavProfileDisplay.GetAvatarInitial(DisplayName);
    }
}
