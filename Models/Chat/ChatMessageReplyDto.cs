using System.Text.Json.Serialization;

namespace FishPi.Desktop.Models.Chat;

/// <summary>v3 消息内嵌的引用/回复快照（若接口返回）。</summary>
public sealed class ChatMessageReplyDto
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("author")]
    public ChatAuthorDto? Author { get; init; }

    [JsonPropertyName("plainText")]
    public string? PlainText { get; init; }

    [JsonPropertyName("plainTextSummary")]
    public string? PlainTextSummary { get; init; }

    [JsonPropertyName("markdown")]
    public string? Markdown { get; init; }
}