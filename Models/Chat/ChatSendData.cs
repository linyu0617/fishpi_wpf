using System.Text.Json.Serialization;

namespace FishPi.Desktop.Models.Chat;

public sealed class ChatSendData
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("createdAt")]
    public long CreatedAt { get; init; }
}