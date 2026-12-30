using System.Text.Json.Serialization;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.Models.Messages;

public sealed class PrivateConversationsData
{
    [JsonPropertyName("list")]
    public List<PrivateConversationDto>? List { get; init; }

    [JsonPropertyName("pagination")]
    public ChatPaginationDto? Pagination { get; init; }
}

public sealed class PrivateConversationDto
{
    [JsonPropertyName("peerId")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? PeerId { get; init; }

    [JsonPropertyName("peerUserId")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? PeerUserId { get; init; }

    [JsonPropertyName("peer")]
    public ChatUserBriefDto? Peer { get; init; }

    [JsonPropertyName("peerUser")]
    public ChatUserBriefDto? PeerUser { get; init; }

    [JsonPropertyName("latestMessage")]
    public PrivateMessageDto? LatestMessage { get; init; }

    [JsonPropertyName("lastMessage")]
    public PrivateMessageDto? LastMessage { get; init; }

    [JsonPropertyName("latestMessageSummary")]
    public string? LatestMessageSummary { get; init; }

    [JsonPropertyName("messagePreview")]
    public string? MessagePreview { get; init; }

    [JsonPropertyName("unreadCount")]
    public int UnreadCount { get; init; }

    public ChatUserBriefDto? EffectivePeer => Peer ?? PeerUser;

    public string? EffectivePeerId => DmPeerIds.Resolve(conversation: this);

    public PrivateMessageDto? EffectiveLatest => LatestMessage ?? LastMessage;

    public string? FallbackPreviewText =>
        !string.IsNullOrWhiteSpace(LatestMessageSummary)
            ? LatestMessageSummary.Trim()
            : string.IsNullOrWhiteSpace(MessagePreview) ? null : MessagePreview.Trim();
}

internal static class DmPeerIds
{
    public static string? Resolve(PrivateConversationDto? conversation = null, ChatUserBriefDto? peer = null)
    {
        if (conversation is not null)
        {
            if (!string.IsNullOrWhiteSpace(conversation.PeerId))
            {
                return conversation.PeerId.Trim();
            }

            if (!string.IsNullOrWhiteSpace(conversation.PeerUserId))
            {
                return conversation.PeerUserId.Trim();
            }

            peer ??= conversation.EffectivePeer;
        }

        if (peer is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(peer.Id))
        {
            return peer.Id.Trim();
        }

        if (!string.IsNullOrWhiteSpace(peer.OId))
        {
            return peer.OId.Trim();
        }

        return null;
    }
}

public sealed class PrivateMessagesData
{
    [JsonPropertyName("list")]
    public List<PrivateMessageDto>? List { get; init; }

    [JsonPropertyName("items")]
    public List<PrivateMessageDto>? Items { get; init; }

    [JsonPropertyName("hasMore")]
    public bool HasMore { get; init; }

    public IReadOnlyList<PrivateMessageDto> EffectiveMessages =>
        (IReadOnlyList<PrivateMessageDto>)(List ?? Items ?? new List<PrivateMessageDto>());
}

public sealed class PrivateMessageDto
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("peerId")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? PeerId { get; init; }

    [JsonPropertyName("sentAt")]
    public string? SentAt { get; init; }

    [JsonPropertyName("createdAt")]
    [JsonConverter(typeof(FlexibleUnixMsJsonConverter))]
    public long CreatedAt { get; init; }

    [JsonPropertyName("content")]
    public string? Content { get; init; }

    [JsonPropertyName("contentHtml")]
    public string? ContentHtml { get; init; }

    [JsonPropertyName("contentText")]
    public string? ContentText { get; init; }

    [JsonPropertyName("summary")]
    public string? Summary { get; init; }

    [JsonPropertyName("preview")]
    public string? Preview { get; init; }

    [JsonPropertyName("markdown")]
    public string? Markdown { get; init; }

    [JsonPropertyName("md")]
    public string? Md { get; init; }

    [JsonPropertyName("fromSelf")]
    public bool FromSelf { get; init; }

    [JsonPropertyName("fromMe")]
    public bool FromMe { get; init; }

    [JsonPropertyName("self")]
    public bool Self { get; init; }

    [JsonPropertyName("author")]
    public ChatAuthorDto? Author { get; init; }

    [JsonPropertyName("senderId")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? SenderId { get; init; }

    [JsonPropertyName("sender")]
    public ChatAuthorDto? Sender { get; init; }
}

public sealed class PrivateMessageSendData
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("peerId")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? PeerId { get; init; }

    [JsonPropertyName("sentAt")]
    public string? SentAt { get; init; }
}

public sealed class PrivateConversationReadData
{
    [JsonPropertyName("changed")]
    public int Changed { get; init; }
}

public sealed class PrivateUnreadCountData
{
    [JsonPropertyName("count")]
    public int Count { get; init; }

    [JsonPropertyName("unreadCount")]
    public int UnreadCount { get; init; }

    public int EffectiveCount => UnreadCount > 0 ? UnreadCount : Count;
}