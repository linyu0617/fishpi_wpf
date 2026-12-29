using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using FishPi.Desktop.Models.Notifications;

namespace FishPi.Desktop.Helpers;

public static partial class NotificationText
{
    private const int CommentedDataType = 3;

    private const int AtDataType = 2;

    public static string ResolveCommenterLabel(NotificationItemDto item)
    {
        if (IsUsablePersonLabel(item.ResolvedCommenterDisplay))
        {
            return item.ResolvedCommenterDisplay!.Trim();
        }

        foreach (var candidate in EnumerateCommenterNameCandidates(item))
        {
            if (IsUsablePersonLabel(candidate))
            {
                return candidate!.Trim();
            }
        }

        var fromSummary = TryParseCommenterFromSummary(item);
        if (IsUsablePersonLabel(fromSummary))
        {
            return fromSummary!.Trim();
        }

        var login = ResolveCommenterLogin(item);
        return IsUsablePersonLabel(login) ? login!.Trim() : "未知用户";
    }

    public static string? ResolveCommenterLogin(NotificationItemDto item)
    {
        if (IsUsableLogin(item.ResolvedCommenterLogin))
        {
            return item.ResolvedCommenterLogin!.Trim();
        }

        if (!string.IsNullOrWhiteSpace(item.Comment?.Author?.UserName)
            && LooksLikeLoginName(item.Comment.Author.UserName))
        {
            return item.Comment.Author.UserName.Trim();
        }

        foreach (var actor in new[] { item.Actor, item.Commenter })
        {
            if (!string.IsNullOrWhiteSpace(actor?.UserName) && LooksLikeLoginName(actor.UserName))
            {
                return actor.UserName.Trim();
            }
        }

        if (!string.IsNullOrWhiteSpace(item.UserName) && LooksLikeLoginName(item.UserName))
        {
            return item.UserName.Trim();
        }

        if (item.ExtensionData is not null)
        {
            foreach (var key in new[] { "commentAuthorName", "userName", "fromUserName", "commentUserName" })
            {
                if (item.ExtensionData.TryGetValue(key, out var element)
                    && TryReadElementText(element, out var text)
                    && LooksLikeLoginName(text))
                {
                    return text.Trim();
                }
            }
        }

        return null;
    }

    private static IEnumerable<string?> EnumerateCommenterNameCandidates(NotificationItemDto item)
    {
        yield return PickActorDisplayName(item.Comment?.Author);

        foreach (var actor in new[] { item.Actor, item.Commenter })
        {
            yield return PickActorDisplayName(actor);
        }

        yield return item.CommentAuthorName;

        yield return item.UserNickname;
        yield return item.UserName;

        if (item.ExtensionData is not null)
        {
            if (item.ExtensionData.TryGetValue("comment", out var commentEl)
                && commentEl.ValueKind == JsonValueKind.Object
                && commentEl.TryGetProperty("author", out var commentAuthorEl)
                && commentAuthorEl.ValueKind == JsonValueKind.Object
                && TryReadActorObjectLabel(commentAuthorEl, out var fromNestedCommentAuthor))
            {
                yield return fromNestedCommentAuthor;
            }

            foreach (var key in new[]
                     {
                         "commentAuthorName",
                         "commentUserName",
                         "fromUserName",
                         "fromUserNickname",
                         "userNickname",
                         "userName",
                     })
            {
                if (item.ExtensionData.TryGetValue(key, out var element)
                    && TryReadElementText(element, out var text))
                {
                    yield return text;
                }
            }

            foreach (var objKey in new[] { "actor", "commenter" })
            {
                if (item.ExtensionData.TryGetValue(objKey, out var actorEl)
                    && actorEl.ValueKind == JsonValueKind.Object
                    && TryReadActorObjectLabel(actorEl, out var fromActor))
                {
                    yield return fromActor;
                }
            }
        }
    }

    private static bool IsCommentedKind(NotificationItemDto item) =>
        string.Equals(item.Type, "commented", StringComparison.OrdinalIgnoreCase)
        || item.DataType == CommentedDataType;

    private static bool IsAtKind(NotificationItemDto item) =>
        string.Equals(item.Type, "at", StringComparison.OrdinalIgnoreCase)
        || item.DataType == AtDataType;

    public static string ResolveSystemActorLabel(NotificationItemDto item)
    {
        var fromArticle = PickActorDisplayName(item.Article?.Author);
        if (IsUsablePersonLabel(fromArticle))
        {
            return fromArticle!.Trim();
        }

        var fromActor = PickActorDisplayName(item.Actor);
        if (IsUsablePersonLabel(fromActor))
        {
            return fromActor!.Trim();
        }

        if (!string.IsNullOrWhiteSpace(item.Title))
        {
            return item.Title.Trim();
        }

        return "系统通知";
    }

    public static string? ResolveSystemActorLogin(NotificationItemDto item)
    {
        if (!string.IsNullOrWhiteSpace(item.Article?.Author?.UserName)
            && LooksLikeLoginName(item.Article.Author.UserName))
        {
            return item.Article.Author.UserName.Trim();
        }

        return ResolveCommenterLogin(item);
    }

    public static string ResolvePointBody(NotificationItemDto item)
    {
        var body = ResolveBody(item);
        return string.IsNullOrWhiteSpace(body) ? "（积分变动说明暂不可用）" : body;
    }

    public static bool IsPointDeduction(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        return message.Contains("扣除", StringComparison.Ordinal);
    }

    public static string ResolveSystemBody(NotificationItemDto item)
    {
        if (!string.IsNullOrWhiteSpace(item.Article?.Preview))
        {
            return NormalizeBody(item.Article.Preview);
        }

        foreach (var candidate in new[] { item.Description, item.Content, item.Summary, item.PlainText })
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return NormalizeBody(candidate);
            }
        }

        if (!string.IsNullOrWhiteSpace(item.DescriptionHtml))
        {
            return NormalizeBody(item.DescriptionHtml);
        }

        var fallback = ResolveBody(item);
        return string.IsNullOrWhiteSpace(fallback) ? "（暂无正文预览）" : fallback;
    }

    /// <summary>旧版 @我 通知的 <c>description</c> / <c>content</c> 兜底（无 <c>comment</c> 时）。</summary>
    public static string ResolveAtFallbackBody(NotificationItemDto item)
    {
        if (!IsAtKind(item))
        {
            return string.Empty;
        }

        foreach (var candidate in new[] { item.Description, item.Content, item.PlainText, item.Text })
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return NormalizeBody(candidate);
            }
        }

        return string.Empty;
    }

    private static string? PickActorDisplayName(NotificationActorDto? actor)
    {
        if (actor is null)
        {
            return null;
        }

        foreach (var candidate in new[]
                 {
                     actor.UserNickname,
                     actor.Nickname,
                     actor.DisplayName,
                     actor.Name,
                     actor.UserName,
                 })
        {
            if (IsUsablePersonLabel(candidate))
            {
                return candidate!.Trim();
            }
        }

        return null;
    }

    private static bool TryReadActorObjectLabel(JsonElement actorEl, out string? name)
    {
        name = null;
        foreach (var key in new[] { "userNickname", "nickname", "displayName", "userName", "name" })
        {
            if (actorEl.TryGetProperty(key, out var prop)
                && TryReadElementText(prop, out var text)
                && IsUsablePersonLabel(text))
            {
                name = text.Trim();
                return true;
            }
        }

        return false;
    }

    private static string? TryParseCommenterFromSummary(NotificationItemDto item)
    {
        foreach (var raw in new[]
                 {
                     item.Summary,
                     item.Description,
                     item.PlainText,
                     item.Preview,
                     item.Text,
                     item.Message,
                 })
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            if (raw.Contains('<') && AnchorTextPattern().Match(raw) is { Success: true } anchor)
            {
                var anchorText = NormalizeBody(anchor.Groups["text"].Value);
                if (IsUsablePersonLabel(anchorText))
                {
                    return anchorText;
                }
            }

            var plain = NormalizeBody(raw);
            var match = LeadingCommenterPattern().Match(plain);
            if (match.Success)
            {
                var who = match.Groups["who"].Value.Trim();
                if (IsUsablePersonLabel(who))
                {
                    return who;
                }
            }
        }

        return null;
    }

    private static bool IsUsablePersonLabel(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim();
        return !trimmed.Equals("摸鱼派", StringComparison.Ordinal)
               && !trimmed.Equals("未知用户", StringComparison.Ordinal);
    }

    private static bool IsUsableLogin(string? text) =>
        !string.IsNullOrWhiteSpace(text) && LooksLikeLoginName(text);

    private static bool LooksLikeLoginName(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length > 0 && trimmed.Length <= 64 && !trimmed.Contains(' ', StringComparison.Ordinal);
    }

    public static string ResolveBody(NotificationItemDto item)
    {
        var comment = ResolveCommentBody(item);
        if (!string.IsNullOrWhiteSpace(comment) && comment != "（评论内容为空）")
        {
            return comment;
        }

        foreach (var candidate in new[]
                 {
                     item.Summary,
                     item.Description,
                     item.PlainText,
                     item.Text,
                     item.Preview,
                     item.Body,
                     item.Message,
                 })
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return NormalizeBody(candidate);
            }
        }

        if (item.ExtensionData is not null)
        {
            foreach (var key in new[] { "summary", "description", "plainText", "text", "message", "body", "preview" })
            {
                if (item.ExtensionData.TryGetValue(key, out var element)
                    && TryReadElementText(element, out var text))
                {
                    return NormalizeBody(text);
                }
            }
        }

        var articleTitle = ResolveArticleTitle(item);
        if (!string.IsNullOrWhiteSpace(articleTitle))
        {
            return articleTitle;
        }

        return "（通知内容暂不可用）";
    }

    public static string ResolveCommentBody(NotificationItemDto item)
    {
        foreach (var candidate in new[]
                 {
                     item.Comment?.Content,
                     item.Comment?.ContentHtml,
                     item.CommentContent,
                     item.Content,
                     item.PlainText,
                     item.Text,
                 })
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return NormalizeBody(candidate);
            }
        }

        if (item.ExtensionData is not null)
        {
            if (item.ExtensionData.TryGetValue("comment", out var commentEl)
                && commentEl.ValueKind == JsonValueKind.Object)
            {
                foreach (var key in new[] { "content", "contentHtml" })
                {
                    if (commentEl.TryGetProperty(key, out var prop)
                        && TryReadElementText(prop, out var nested)
                        && !string.IsNullOrWhiteSpace(nested))
                    {
                        return NormalizeBody(nested);
                    }
                }
            }

            foreach (var key in new[] { "commentContent", "content", "plainText", "text" })
            {
                if (item.ExtensionData.TryGetValue(key, out var element)
                    && TryReadElementText(element, out var text))
                {
                    return NormalizeBody(text);
                }
            }
        }

        return string.Empty;
    }

    public static string? ResolveArticleTitle(NotificationItemDto item)
    {
        foreach (var candidate in new[]
                 {
                     item.ArticleTitle,
                     item.CommentArticleTitle,
                     item.TargetTitle,
                     item.Target?.ArticleTitle,
                     item.Target?.Title,
                     item.Article?.Title,
                     item.Title,
                 })
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return NormalizeBody(candidate);
            }
        }

        if (item.ExtensionData is not null)
        {
            foreach (var key in new[] { "articleTitle", "commentArticleTitle", "targetTitle", "title" })
            {
                if (item.ExtensionData.TryGetValue(key, out var element)
                    && TryReadElementText(element, out var text))
                {
                    return NormalizeBody(text);
                }
            }

            if (item.ExtensionData.TryGetValue("target", out var targetEl)
                && targetEl.ValueKind == JsonValueKind.Object)
            {
                if (targetEl.TryGetProperty("title", out var t) && TryReadElementText(t, out var title))
                {
                    return NormalizeBody(title);
                }

                if (targetEl.TryGetProperty("articleTitle", out var at) && TryReadElementText(at, out var articleTitle))
                {
                    return NormalizeBody(articleTitle);
                }
            }

            if (item.ExtensionData.TryGetValue("article", out var articleEl)
                && articleEl.ValueKind == JsonValueKind.Object
                && articleEl.TryGetProperty("title", out var articleTitleEl)
                && TryReadElementText(articleTitleEl, out var nestedTitle))
            {
                return NormalizeBody(nestedTitle);
            }
        }

        return null;
    }

    public static string? ResolveArticleAuthorLabel(NotificationItemDto item)
    {
        if (!string.IsNullOrWhiteSpace(item.CommentArticleAuthorName))
        {
            return item.CommentArticleAuthorName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(item.Article?.AuthorName))
        {
            return item.Article.AuthorName.Trim();
        }

        if (item.Article?.Author is { } articleAuthor)
        {
            var fromAuthor = PickActorDisplayName(articleAuthor);
            if (!string.IsNullOrWhiteSpace(fromAuthor))
            {
                return fromAuthor;
            }
        }

        if (!string.IsNullOrWhiteSpace(item.AuthorName)
            && (IsAtKind(item) || IsCommentedKind(item)))
        {
            return item.AuthorName.Trim();
        }

        if (item.ExtensionData is not null)
        {
            foreach (var key in new[] { "commentArticleAuthorName", "articleAuthorName", "articleAuthor" })
            {
                if (item.ExtensionData.TryGetValue(key, out var element)
                    && TryReadElementText(element, out var text))
                {
                    return text.Trim();
                }
            }
        }

        return null;
    }

    public static DateTimeOffset? ResolveCreatedAt(NotificationItemDto item)
    {
        var fromSent = SessionListTimeFormat.FromApiSentAt(item.SentAt);
        if (fromSent is not null)
        {
            return fromSent;
        }

        var fromMs = SessionListTimeFormat.FromApiCreatedAt(item.CreatedAt);
        if (fromMs is not null)
        {
            return fromMs;
        }

        if (item.Comment?.CreatedAt > 0)
        {
            var fromCommentMs = SessionListTimeFormat.FromApiCreatedAt(item.Comment.CreatedAt);
            if (fromCommentMs is not null)
            {
                return fromCommentMs;
            }
        }

        if (!string.IsNullOrWhiteSpace(item.CommentCreateTime)
            && DateTimeOffset.TryParse(
                item.CommentCreateTime.Trim(),
                CultureInfo.CurrentCulture,
                DateTimeStyles.AssumeLocal,
                out var commentLegacy))
        {
            return commentLegacy;
        }

        if (!string.IsNullOrWhiteSpace(item.CreateTime)
            && DateTimeOffset.TryParse(
                item.CreateTime.Trim(),
                CultureInfo.CurrentCulture,
                DateTimeStyles.AssumeLocal,
                out var legacy))
        {
            return legacy;
        }

        return SessionListTimeFormat.FromApiSentAt(item.CreateTime);
    }

    public static string NormalizeBody(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.Length == 0)
        {
            return trimmed;
        }

        if (trimmed.Contains('<') && trimmed.Contains('>'))
        {
            trimmed = HtmlTagPattern().Replace(trimmed, " ");
        }

        return Regex.Replace(trimmed, "\\s+", " ").Trim();
    }

    private static bool TryReadElementText(JsonElement element, out string text)
    {
        text = string.Empty;
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                text = element.GetString() ?? string.Empty;
                return text.Length > 0;
            case JsonValueKind.Number:
                text = element.ToString();
                return true;
            case JsonValueKind.True:
            case JsonValueKind.False:
                text = element.GetBoolean().ToString();
                return true;
            default:
                return false;
        }
    }

    [GeneratedRegex("<a\\b[^>]*>(?<text>[^<]+)</a>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AnchorTextPattern();

    [GeneratedRegex(
        @"^(?<who>.+?)(?:\s*(?:评论了|回复了|在《|在「|：|:))",
        RegexOptions.CultureInvariant)]
    private static partial Regex LeadingCommenterPattern();

    [GeneratedRegex("<[^>]+>", RegexOptions.CultureInvariant)]
    private static partial Regex HtmlTagPattern();
}