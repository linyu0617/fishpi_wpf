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
        string? cardDetail = null)
    {
        MessageId = messageId;
        CreatedAt = createdAt;
        AuthorName = authorName;
        AuthorAccountKey = authorAccountKey;
        AuthorLoginName = authorLoginName;
        IsOutgoing = isOutgoing;
        AvatarText = NavProfileDisplay.GetAvatarInitial(authorName);
        Kind = kind;
        DisplayText = previewText;
        ReplyAuthor = replyAuthor;
        ReplyPreview = replyPreview;
        ClientTag = clientTag;
        CardTitle = cardTitle;
        CardDetail = cardDetail;
        ShowAvatar = true;
        ShowAuthorHeader = true;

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

    public ChatMessageDisplayKind Kind { get; }

    /// <summary>会话列表预览等使用的单行摘要。</summary>
    public string DisplayText { get; }

    public string? ReplyAuthor { get; }

    public string? ReplyPreview { get; }

    public bool HasReply => !string.IsNullOrWhiteSpace(ReplyPreview);

    public string ReplyHeader => string.IsNullOrWhiteSpace(ReplyAuthor)
        ? "引用："
        : $"{ReplyAuthor}：";

    public string MessageTimeText => SessionListTimeFormat.FormatLastMessageTime(CreatedAt);

    public string? ClientTag { get; }

    public string? CardTitle { get; }

    public string? CardDetail { get; }

    public bool IsCardKind => Kind is ChatMessageDisplayKind.RedPacket or ChatMessageDisplayKind.Weather
        or ChatMessageDisplayKind.Music;

    public ObservableCollection<ChatMessageSegment> Segments { get; } = new();
}