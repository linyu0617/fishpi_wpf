using FishPi.Desktop.Models.Notifications;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Helpers;

/// <summary>功能模块通知频道 → 聊天气泡 VM；勿用于大厅/私信。</summary>
public static class NotificationPresentation
{
    public static ChatMessageItemViewModel ToMessageItem(
        NotificationItemDto item,
        NotificationChannelDefinition channel)
    {
        return channel.Kind switch
        {
            "commented" => ToArticleInteractionMessageItem(item, isAtMention: false),
            "at" => ToArticleInteractionMessageItem(item, isAtMention: true),
            "system" => ToSystemMessageItem(item),
            "point" => ToPointMessageItem(item),
            _ => ToGenericMessageItem(item, channel.Title),
        };
    }

    private static ChatMessageItemViewModel ToPointMessageItem(NotificationItemDto item)
    {
        var id = item.EffectiveId;
        if (id.Length == 0)
        {
            id = Guid.NewGuid().ToString("N");
        }

        var createdAt = item.ResolveCreatedAt();
        var body = NotificationText.ResolvePointBody(item);
        var isDeduction = NotificationText.IsPointDeduction(body);
        var fill = isDeduction
            ? ChatUiConstants.PointDeductionBubbleFill
            : ChatUiConstants.PointGainBubbleFill;
        var foreground = isDeduction
            ? ChatUiConstants.PointDeductionBubbleForeground
            : ChatUiConstants.PointGainBubbleForeground;
        var timeText = SessionListTimeFormat.FormatNotificationDetailTime(createdAt);

        return new ChatMessageItemViewModel(
            id,
            createdAt,
            "积分",
            authorAccountKey: "point-ledger",
            authorLoginName: null,
            isOutgoing: false,
            ChatMessageDisplayKind.Text,
            body,
            segments: new[] { new ChatMessageSegment { Kind = ChatMessageSegmentKind.Plain, Text = body } },
            messageTimeText: timeText,
            bubbleKind: MessageBubbleKind.Feature,
            hideAvatarAndAuthorHeader: true,
            featureBubbleFill: fill,
            featureBubbleForeground: foreground,
            isPointLedger: true);
    }

    private static ChatMessageItemViewModel ToSystemMessageItem(NotificationItemDto item)
    {
        var id = item.EffectiveId;
        if (id.Length == 0)
        {
            id = Guid.NewGuid().ToString("N");
        }

        var createdAt = item.ResolveCreatedAt();
        var actor = item.ResolveSystemActorLabel();
        var login = item.ResolveSystemActorLogin();
        var articleTitle = item.ResolveArticleTitle();
        var body = item.ResolveSystemBody();

        var replyPreview = string.IsNullOrWhiteSpace(articleTitle)
            ? item.Description?.Trim() ?? "（公告不可用）"
            : articleTitle;

        var headline = string.IsNullOrWhiteSpace(articleTitle)
            ? replyPreview
            : articleTitle;
        var preview = $"{actor}：{headline}";
        var timeText = SessionListTimeFormat.FormatNotificationDetailTime(createdAt);
        var accountKey = login ?? actor;

        return new ChatMessageItemViewModel(
            id,
            createdAt,
            actor,
            authorAccountKey: accountKey,
            authorLoginName: login,
            isOutgoing: false,
            ChatMessageDisplayKind.Text,
            preview,
            segments: new[] { new ChatMessageSegment { Kind = ChatMessageSegmentKind.Plain, Text = body } },
            replyAuthor: "系统通知",
            replyPreview: replyPreview,
            messageTimeText: timeText,
            bubbleKind: MessageBubbleKind.Feature);
    }

    /// <summary>回帖 / @我：v3 <c>comment</c> + <c>article</c>，或旧版平铺字段。</summary>
    private static ChatMessageItemViewModel ToArticleInteractionMessageItem(
        NotificationItemDto item,
        bool isAtMention)
    {
        var id = item.EffectiveId;
        if (id.Length == 0)
        {
            id = Guid.NewGuid().ToString("N");
        }

        var createdAt = item.ResolveCreatedAt();
        var actor = item.ResolveCommenterLabel();
        var login = item.ResolveCommenterLogin();
        var articleTitle = item.ResolveArticleTitle();
        var articleAuthor = item.ResolveArticleAuthorLabel();
        var body = item.ResolveCommentBody();
        if (string.IsNullOrWhiteSpace(body) && isAtMention)
        {
            body = NotificationText.ResolveAtFallbackBody(item);
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            body = NotificationText.ResolveBody(item);
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            body = isAtMention ? "（@ 内容为空）" : "（评论内容为空）";
        }

        var replyPreview = string.IsNullOrWhiteSpace(articleTitle)
            ? "（帖子已不可读或已删除）"
            : articleTitle;

        var replyAuthor = BuildInteractionReplyAuthor(isAtMention, articleAuthor);

        var previewTitle = string.IsNullOrWhiteSpace(articleTitle) ? "某帖子" : articleTitle;
        var preview = isAtMention
            ? $"{actor} 在《{previewTitle}》@了你：{body}"
            : $"{actor} 评论了《{previewTitle}》：{body}";
        var timeText = SessionListTimeFormat.FormatNotificationDetailTime(createdAt);
        var accountKey = login ?? actor;

        return new ChatMessageItemViewModel(
            id,
            createdAt,
            actor,
            authorAccountKey: accountKey,
            authorLoginName: login,
            isOutgoing: false,
            ChatMessageDisplayKind.Text,
            preview,
            segments: new[] { new ChatMessageSegment { Kind = ChatMessageSegmentKind.Plain, Text = body } },
            replyAuthor: replyAuthor,
            replyPreview: replyPreview,
            messageTimeText: timeText,
            bubbleKind: MessageBubbleKind.Feature);
    }

    private static string BuildInteractionReplyAuthor(bool isAtMention, string? articleAuthor)
    {
        if (isAtMention)
        {
            return string.IsNullOrWhiteSpace(articleAuthor)
                ? "@我 · 帖子"
                : $"@我 · 作者 {articleAuthor}";
        }

        return string.IsNullOrWhiteSpace(articleAuthor)
            ? "回帖 · 你的帖子"
            : $"回帖 · 作者 {articleAuthor}";
    }

    private static ChatMessageItemViewModel ToGenericMessageItem(NotificationItemDto item, string channelTitle)
    {
        var id = item.EffectiveId;
        if (id.Length == 0)
        {
            id = Guid.NewGuid().ToString("N");
        }

        var createdAt = item.ResolveCreatedAt();
        var actor = item.ResolveCommenterLabel();
        var body = item.ResolvePrimaryText();
        var preview = $"{actor}：{body}";
        var timeText = SessionListTimeFormat.FormatNotificationDetailTime(createdAt);

        return new ChatMessageItemViewModel(
            id,
            createdAt,
            actor,
            authorAccountKey: channelTitle,
            authorLoginName: item.ResolveCommenterLogin(),
            isOutgoing: false,
            ChatMessageDisplayKind.Text,
            preview,
            segments: new[] { new ChatMessageSegment { Kind = ChatMessageSegmentKind.Plain, Text = body } },
            messageTimeText: timeText,
            bubbleKind: MessageBubbleKind.Feature);
    }

    public static string FormatArticleInteractionSessionPreview(NotificationItemDto item, bool isAtMention)
    {
        var who = item.ResolveCommenterLabel();
        var title = item.ResolveArticleTitle();
        var snippet = item.ResolveCommentBody();
        if (string.IsNullOrWhiteSpace(snippet) && isAtMention)
        {
            snippet = NotificationText.ResolveAtFallbackBody(item);
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return isAtMention ? $"{who} @了你" : $"{who} 评论了你的帖子";
        }

        if (string.IsNullOrWhiteSpace(snippet))
        {
            return isAtMention ? $"{who} · 《{title}》" : $"{who} · 《{title}》";
        }

        const int max = 48;
        if (snippet.Length > max)
        {
            snippet = snippet[..max] + "…";
        }

        return isAtMention
            ? $"{who} · 《{title}》：{snippet}"
            : $"{who} · 《{title}》：{snippet}";
    }

    public static string FormatSystemSessionPreview(NotificationItemDto item)
    {
        var title = item.ResolveArticleTitle();
        if (string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(item.Description))
        {
            title = item.Description.Trim();
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return "系统通知";
        }

        var snippet = item.ResolveSystemBody();
        const int max = 48;
        if (snippet.Length > max)
        {
            snippet = snippet[..max] + "…";
        }

        return $"《{title}》：{snippet}";
    }

    public static string FormatPointSessionPreview(NotificationItemDto item)
    {
        var body = NotificationText.ResolvePointBody(item);
        const int max = 56;
        if (body.Length > max)
        {
            body = body[..max] + "…";
        }

        return body;
    }
}