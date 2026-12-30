using System.Text.Json;
using System.Text.Json.Serialization;
using FishPi.Desktop.Helpers;

namespace FishPi.Desktop.Models.Chat;

public sealed class ChatTopicData
{
    [JsonPropertyName("text")]
    public string? Text { get; init; }

    [JsonPropertyName("cost")]
    public int? Cost { get; init; }

    [JsonPropertyName("revision")]
    public string? Revision { get; init; }
}

public sealed class ChatTopicUpdateResult
{
    public bool Success { get; init; }

    public string? TopicText { get; init; }

    public int? Cost { get; init; }

    public string? ErrorMessage { get; init; }

    public static ChatTopicUpdateResult Ok(string? topicText, int? cost) =>
        new() { Success = true, TopicText = topicText, Cost = cost };

    public static ChatTopicUpdateResult Fail(string message) =>
        new() { ErrorMessage = message };
}

public sealed class ChatMessagesData
{
    [JsonPropertyName("list")]
    public List<ChatMessageDto>? List { get; init; }

    [JsonPropertyName("items")]
    public List<ChatMessageDto>? Items { get; init; }

    [JsonPropertyName("hasMore")]
    public bool HasMore { get; init; }

    [JsonPropertyName("nextBefore")]
    public string? NextBefore { get; init; }

    public IReadOnlyList<ChatMessageDto> EffectiveMessages =>
        (IReadOnlyList<ChatMessageDto>)(List ?? Items ?? new List<ChatMessageDto>());
}

public sealed class ChatMessageDto
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("createdAt")]
    [JsonConverter(typeof(FlexibleUnixMsJsonConverter))]
    public long CreatedAt { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>正文：可能是字符串，也可能是红包/音乐等 JSON 对象。</summary>
    [JsonPropertyName("content")]
    public JsonElement Content { get; init; }

    [JsonPropertyName("contentHtml")]
    public string? ContentHtml { get; init; }

    [JsonPropertyName("md")]
    public string? Md { get; init; }

    [JsonPropertyName("markdown")]
    public string? Markdown { get; init; }

    [JsonPropertyName("card")]
    public JsonElement Card { get; init; }

    /// <summary>小尾巴快照，通常为 <c>{"text":"..."}</c>。</summary>
    [JsonPropertyName("tail")]
    public JsonElement Tail { get; init; }

    [JsonPropertyName("client")]
    public string? Client { get; init; }

    [JsonPropertyName("replyMessageId")]
    public string? ReplyMessageId { get; init; }

    [JsonPropertyName("replyToMessageId")]
    public string? ReplyToMessageId { get; init; }

    public string? EffectiveReplyMessageId => ReplyMessageId ?? ReplyToMessageId;

    /// <summary>引用快照（结构因版本而异，解析失败时忽略）。</summary>
    [JsonPropertyName("reply")]
    public JsonElement Reply { get; init; }

    [JsonPropertyName("replyTo")]
    public JsonElement ReplyTo { get; init; }

    [JsonPropertyName("quotedMessage")]
    public JsonElement QuotedMessage { get; init; }

    [JsonPropertyName("author")]
    [JsonConverter(typeof(FlexibleChatAuthorJsonConverter))]
    public ChatAuthorDto? Author { get; init; }
}

public sealed class ChatAuthorDto
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("oId")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? OId { get; init; }

    [JsonPropertyName("userName")]
    public string? UserName { get; init; }

    [JsonPropertyName("userNickname")]
    public string? UserNickname { get; init; }

    [JsonPropertyName("nickname")]
    public string? Nickname { get; init; }

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; init; }
}

public sealed class ChatOnlineUsersData
{
    [JsonPropertyName("list")]
    public List<ChatUserBriefDto>? List { get; init; }

    [JsonPropertyName("users")]
    public List<ChatUserBriefDto>? Users { get; init; }

    [JsonPropertyName("items")]
    public List<ChatUserBriefDto>? Items { get; init; }

    [JsonPropertyName("pagination")]
    public ChatPaginationDto? Pagination { get; init; }

    [JsonPropertyName("hasMore")]
    public bool? HasMore { get; init; }

    public IReadOnlyList<ChatUserBriefDto> EffectiveUsers =>
        (IReadOnlyList<ChatUserBriefDto>)(List ?? Users ?? Items ?? new List<ChatUserBriefDto>());
}

[JsonConverter(typeof(FlexibleChatUserBriefJsonConverter))]
public sealed class ChatUserBriefDto
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("oId")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? OId { get; init; }

    [JsonPropertyName("userName")]
    public string? UserName { get; init; }

    [JsonPropertyName("userAvatarURL")]
    public string? UserAvatarURL { get; init; }

    [JsonPropertyName("userNickname")]
    public string? UserNickname { get; init; }

    [JsonPropertyName("nickname")]
    public string? Nickname { get; init; }

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; init; }

    public string? EffectiveNickname =>
        FirstNonEmpty(UserNickname, Nickname, DisplayName);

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

public sealed class ChatPaginationDto
{
    [JsonPropertyName("p")]
    public int Page { get; init; }

    [JsonPropertyName("size")]
    public int Size { get; init; }

    [JsonPropertyName("total")]
    public int Total { get; init; }

    [JsonPropertyName("pageCount")]
    public int PageCount { get; init; }
}

public sealed class ChatRoomSnapshot
{
    public string? TopicText { get; init; }

    public int OnlineVisibleTotal { get; init; }

    public IReadOnlyList<ChatMessageDto> Messages { get; init; } = Array.Empty<ChatMessageDto>();

    public bool HasMoreMessages { get; init; }

    public string? LoadError { get; init; }
}