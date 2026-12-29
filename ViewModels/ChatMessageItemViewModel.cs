using System.Collections.ObjectModel;
using FishPi.Desktop.Helpers;

namespace FishPi.Desktop.ViewModels;

public enum ChatMessageDisplayKind
{
    Text,
    Unavailable,
    RedPacket,
    Weather,
    Music,
}

/// <summary>消息气泡所用表面：聊天模块与功能模块分流。</summary>
public enum MessageBubbleKind
{
    Chat,
    Feature,
}

public sealed class ChatMessageItemViewModel
{
    public ChatMessageItemViewModel(
        string messageId,
        DateTimeOffset? createdAt,
        string authorName,
        string authorAccountKey,
        string? authorLoginName,
        bool isOutgoing,
        ChatMessageDisplayKind kind,
        string previewText,
        IReadOnlyList<ChatMessageSegment>? segments = null,
        string? replyAuthor = null,
        string? replyPreview = null,
        string? clientTag = null,
        string? cardTitle = null,
        string? cardDetail = null,
        string? messageTimeText = null,
        MessageBubbleKind bubbleKind = MessageBubbleKind.Chat,
        string? avatarBackground = null,
        bool hideAvatarAndAuthorHeader = false,
        string? featureBubbleFill = null,
        string? featureBubbleForeground = null,
        bool isPointLedger = false)
    {
        MessageId = messageId;
        CreatedAt = createdAt;
        _messageTimeTextOverride = string.IsNullOrWhiteSpace(messageTimeText) ? null : messageTimeText.Trim();
        AuthorName = authorName;
        AuthorAccountKey = authorAccountKey;
        AuthorLoginName = authorLoginName;
        IsOutgoing = isOutgoing;
        BubbleKind = bubbleKind;
        AvatarText = NavProfileDisplay.GetAvatarInitial(authorName);
        AvatarBackground = string.IsNullOrWhiteSpace(avatarBackground)
            ? ChatUiConstants.ChatAvatarBackground
            : avatarBackground.Trim();
        Kind = kind;
        DisplayText = previewText;
        ReplyAuthor = replyAuthor;
        ReplyPreview = replyPreview;
        ClientTag = clientTag;
        CardTitle = cardTitle;
        CardDetail = cardDetail;
        IsPointLedger = isPointLedger;
        ShowAvatar = !hideAvatarAndAuthorHeader;
        ShowAuthorHeader = !hideAvatarAndAuthorHeader;
        FeatureBubbleFill = string.IsNullOrWhiteSpace(featureBubbleFill)
            ? ChatUiConstants.FeatureBubbleFillDefault
            : featureBubbleFill.Trim();
        FeatureBubbleForeground = string.IsNullOrWhiteSpace(featureBubbleForeground)
            ? ChatUiConstants.FeatureBubbleForegroundDefault
            : featureBubbleForeground.Trim();

        foreach (var segment in segments ?? Array.Empty<ChatMessageSegment>())
        {
            Segments.Add(segment);
        }
    }

    public string MessageId { get; }

    public DateTimeOffset? CreatedAt { get; }

    public string AuthorName { get; }

    /// <summary>用于连发合并（通常为 userName）。</summary>
    public string AuthorAccountKey { get; }

    public string? AuthorLoginName { get; }

    public bool IsOutgoing { get; }

    public bool ShowAvatar { get; set; }

    public bool ShowAuthorHeader { get; set; }

    public string AvatarText { get; }

    public MessageBubbleKind BubbleKind { get; }

    /// <summary>功能模块：仿钉钉首字头像底色（按评论者账号稳定取色）。</summary>
    public string AvatarBackground { get; }

    public bool IsFeatureBubble => BubbleKind == MessageBubbleKind.Feature;

    public bool IsPointLedger { get; }

    public string FeatureBubbleFill { get; }

    public string FeatureBubbleForeground { get; }

    public bool ShowFeatureTimestampOnly =>
        !ShowAuthorHeader && !string.IsNullOrWhiteSpace(MessageTimeText);

    public ChatMessageDisplayKind Kind { get; }

    /// <summary>会话列表预览等使用的单行摘要。</summary>
    public string DisplayText { get; }

    public string? ReplyAuthor { get; }

    public string? ReplyPreview { get; }

    public bool HasReply => !string.IsNullOrWhiteSpace(ReplyPreview);

    public string ReplyHeader => string.IsNullOrWhiteSpace(ReplyAuthor)
        ? "引用："
        : $"{ReplyAuthor}：";

    private readonly string? _messageTimeTextOverride;

    public string MessageTimeText =>
        _messageTimeTextOverride ?? SessionListTimeFormat.FormatLastMessageTime(CreatedAt);

    public string? ClientTag { get; }

    public string? CardTitle { get; }

    public string? CardDetail { get; }

    public bool IsCardKind => Kind is ChatMessageDisplayKind.RedPacket or ChatMessageDisplayKind.Weather
        or ChatMessageDisplayKind.Music;

    public ObservableCollection<ChatMessageSegment> Segments { get; } = new();
}