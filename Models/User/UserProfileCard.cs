namespace FishPi.Desktop.Models.User;

public sealed class UserProfileCard
{
    public string DisplayName { get; init; } = "—";

    public string? LoginUserName { get; init; }

    /// <summary>账号 ID，私信 peerId 对齐用。</summary>
    public string? UserId { get; init; }

    public string? UserIntro { get; init; }

    public string? SocialSummary { get; init; }

    public string UserNumber { get; init; } = "—";

    public string OnlineMinutes { get; init; } = "—";

    public string TodayActivity { get; init; } = "—";

    public string CheckInStatus { get; init; } = "—";

    public string Points { get; init; } = "—";

    public string ParkCoins { get; init; } = "—";
}