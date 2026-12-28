using System.Text.Json.Serialization;

namespace FishPi.Desktop.Models.User;

/// <summary>GET /api/v3/me 本人资料（不含活跃度、签到、游园币）。</summary>
public sealed class MeData
{
    [JsonPropertyName("oId")]
    public string? OId { get; init; }

    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("userName")]
    public string? UserName { get; init; }

    [JsonPropertyName("userNickname")]
    public string? UserNickname { get; init; }

    [JsonPropertyName("userPoint")]
    public int? UserPoint { get; init; }

    [JsonPropertyName("userNo")]
    public string? UserNo { get; init; }

    [JsonPropertyName("onlineMinute")]
    public int? OnlineMinute { get; init; }
}