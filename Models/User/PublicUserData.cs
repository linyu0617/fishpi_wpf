using System.Text.Json.Serialization;

namespace FishPi.Desktop.Models.User;

/// <summary>GET /api/v3/users/{userName} 公开资料。</summary>
public sealed class PublicUserData
{
    [JsonPropertyName("userName")]
    public string? UserName { get; init; }

    [JsonPropertyName("userNickname")]
    public string? UserNickname { get; init; }

    [JsonPropertyName("userNo")]
    public string? UserNo { get; init; }

    [JsonPropertyName("oId")]
    public string? OId { get; init; }

    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("userPoint")]
    public int? UserPoint { get; init; }

    [JsonPropertyName("onlineMinute")]
    public int? OnlineMinute { get; init; }

    [JsonPropertyName("userRole")]
    public string? UserRole { get; init; }

    [JsonPropertyName("userIntro")]
    public string? UserIntro { get; init; }

    [JsonPropertyName("followerCount")]
    public int? FollowerCount { get; init; }

    [JsonPropertyName("followingUserCount")]
    public int? FollowingUserCount { get; init; }

    [JsonPropertyName("userOnlineFlag")]
    public bool? UserOnlineFlag { get; init; }
}