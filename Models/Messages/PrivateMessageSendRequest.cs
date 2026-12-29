using System.Text.Json.Serialization;

namespace FishPi.Desktop.Models.Messages;

/// <summary>POST /api/v3/me/conversations/{peerId}/messages 请求体（仅允许 content）。</summary>
internal sealed class PrivateMessageSendRequest
{
    [JsonConstructor]
    public PrivateMessageSendRequest(string content) => Content = content;

    [JsonPropertyName("content")]
    public string Content { get; }
}