using System.Text.Json;
using System.Text.RegularExpressions;
using FishPi.Desktop.Models.Notifications;

namespace FishPi.Desktop.Helpers;

/// <summary>从通知原始 JSON 补全 DTO 未映射的评论者字段（v3/旧版混用）。</summary>
internal static partial class NotificationItemRawParser
{
    private const int CommentedDataType = 3;

    public static string? ResolveCommenterDisplay(JsonElement el, NotificationItemDto? dto = null)
    {
        foreach (var candidate in CollectCommenterCandidates(el, dto))
        {
            if (IsUsableLabel(candidate))
            {
                return candidate!.Trim();
            }
        }

        return null;
    }

    public static string? ResolveCommenterLogin(JsonElement el, NotificationItemDto? dto = null)
    {
        if (el.TryGetProperty("comment", out var commentRoot)
            && commentRoot.ValueKind == JsonValueKind.Object
            && TryReadLoginFromUserObject(commentRoot, "author", out var fromCommentAuthor))
        {
            return fromCommentAuthor;
        }

        if (!string.IsNullOrWhiteSpace(dto?.Comment?.Author?.UserName)
            && LooksLikeLoginName(dto.Comment.Author.UserName))
        {
            return dto.Comment.Author.UserName.Trim();
        }

        if (TryReadLoginFromUserObject(el, "actor", out var fromActor))
        {
            return fromActor;
        }

        if (TryReadLoginFromUserObject(el, "commenter", out var fromCommenter))
        {
            return fromCommenter;
        }

        foreach (var key in new[] { "commentAuthorName", "userName", "fromUserName", "commentUserName" })
        {
            if (TryReadString(el, key, out var text) && LooksLikeLoginName(text))
            {
                return text.Trim();
            }
        }

        if (TryReadString(el, "summary", out var summaryHtml))
        {
            var fromHref = TryExtractMemberLoginFromHtml(summaryHtml);
            if (!string.IsNullOrWhiteSpace(fromHref))
            {
                return fromHref;
            }
        }

        return dto?.UserName?.Trim();
    }

    private static IEnumerable<string?> CollectCommenterCandidates(JsonElement el, NotificationItemDto? dto)
    {
        if (!string.IsNullOrWhiteSpace(dto?.ResolvedCommenterDisplay))
        {
            yield return dto.ResolvedCommenterDisplay;
        }

        yield return PickActorDisplayName(dto?.Comment?.Author);

        if (el.TryGetProperty("comment", out var commentEl) && commentEl.ValueKind == JsonValueKind.Object
            && TryReadUserLabel(commentEl, "author", out var commentAuthorLabel))
        {
            yield return commentAuthorLabel;
        }

        if (TryReadUserLabel(el, "actor", out var actorLabel))
        {
            yield return actorLabel;
        }

        if (TryReadUserLabel(el, "commenter", out var commenterLabel))
        {
            yield return commenterLabel;
        }

        foreach (var key in new[]
                 {
                     "commentAuthorName",
                     "fromUserNickname",
                     "fromUserName",
                     "commentUserName",
                     "userNickname",
                 })
        {
            if (TryReadString(el, key, out var text))
            {
                yield return text;
            }
        }

        if (TryReadString(el, "summary", out var summaryHtml))
        {
            yield return TryExtractFirstAnchorText(summaryHtml);
            yield return TryParseLeadingNameFromSummary(NotificationText.NormalizeBody(summaryHtml));
        }

        foreach (var key in new[] { "description", "plainText", "preview", "text", "message" })
        {
            if (TryReadString(el, key, out var text))
            {
                yield return TryParseLeadingNameFromSummary(NotificationText.NormalizeBody(text));
            }
        }

        if (!string.IsNullOrWhiteSpace(dto?.CommentAuthorName))
        {
            yield return dto.CommentAuthorName;
        }

        if (!string.IsNullOrWhiteSpace(dto?.UserNickname))
        {
            yield return dto.UserNickname;
        }

        if (!string.IsNullOrWhiteSpace(dto?.UserName))
        {
            yield return dto.UserName;
        }
    }

    private static bool IsCommentedElement(JsonElement el, NotificationItemDto? dto)
    {
        if (dto?.DataType == CommentedDataType)
        {
            return true;
        }

        if (string.Equals(dto?.Type, "commented", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (TryReadString(el, "type", out var type) &&
            string.Equals(type, "commented", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return TryReadInt(el, "dataType", out var dt) && dt == CommentedDataType;
    }

    private static bool TryReadUserLabel(JsonElement root, string objectKey, out string? label)
    {
        label = null;
        if (!root.TryGetProperty(objectKey, out var obj) || obj.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        label = PickUserLabel(obj);
        return IsUsableLabel(label);
    }

    private static bool TryReadLoginFromUserObject(JsonElement root, string objectKey, out string? login)
    {
        login = null;
        if (!root.TryGetProperty(objectKey, out var obj) || obj.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (TryReadString(obj, "userName", out var userName) && LooksLikeLoginName(userName))
        {
            login = userName.Trim();
            return true;
        }

        return false;
    }

    private static string? PickActorDisplayName(NotificationActorDto? actor)
    {
        if (actor is null)
        {
            return null;
        }

        foreach (var key in new[]
                 {
                     actor.UserNickname,
                     actor.Nickname,
                     actor.DisplayName,
                     actor.Name,
                     actor.UserName,
                 })
        {
            if (IsUsableLabel(key))
            {
                return key!.Trim();
            }
        }

        return null;
    }

    private static string? PickUserLabel(JsonElement user)
    {
        foreach (var key in new[]
                 {
                     "userNickname",
                     "nickname",
                     "displayName",
                     "userName",
                     "name",
                     "title",
                 })
        {
            if (TryReadString(user, key, out var text) && IsUsableLabel(text))
            {
                return text.Trim();
            }
        }

        return null;
    }

    private static string? TryExtractFirstAnchorText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var match = AnchorTextPattern().Match(html);
        if (!match.Success)
        {
            return null;
        }

        var text = NotificationText.NormalizeBody(match.Groups["text"].Value);
        return IsUsableLabel(text) ? text : null;
    }

    private static string? TryExtractMemberLoginFromHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var match = MemberHrefPattern().Match(html);
        if (!match.Success)
        {
            return null;
        }

        var login = match.Groups["login"].Value.Trim();
        return LooksLikeLoginName(login) ? login : null;
    }

    private static string? TryParseLeadingNameFromSummary(string? plain)
    {
        if (string.IsNullOrWhiteSpace(plain))
        {
            return null;
        }

        var match = LeadingCommenterPattern().Match(plain.Trim());
        if (!match.Success)
        {
            return null;
        }

        var who = match.Groups["who"].Value.Trim();
        return IsUsableLabel(who) ? who : null;
    }

    private static bool IsUsableLabel(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim();
        if (trimmed.Equals("摸鱼派", StringComparison.Ordinal)
            || trimmed.Equals("未知用户", StringComparison.Ordinal))
        {
            return false;
        }

        return trimmed.Length is >= 1 and <= 64;
    }

    private static bool LooksLikeLoginName(string text) =>
        !string.IsNullOrWhiteSpace(text)
        && text.Trim().Length <= 64
        && !text.Contains(' ', StringComparison.Ordinal);

    private static bool TryReadString(JsonElement el, string key, out string text)
    {
        text = string.Empty;
        if (!el.TryGetProperty(key, out var prop))
        {
            return false;
        }

        if (prop.ValueKind == JsonValueKind.String)
        {
            text = prop.GetString() ?? string.Empty;
            return text.Length > 0;
        }

        if (prop.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
        {
            text = prop.ToString();
            return true;
        }

        return false;
    }

    private static bool TryReadInt(JsonElement el, string key, out int value)
    {
        value = 0;
        if (!el.TryGetProperty(key, out var prop))
        {
            return false;
        }

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out value))
        {
            return true;
        }

        return prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), out value);
    }

    [GeneratedRegex("<a\\b[^>]*>(?<text>[^<]+)</a>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AnchorTextPattern();

    [GeneratedRegex("href=[\"']/?member/(?<login>[^\"'/?#]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MemberHrefPattern();

    [GeneratedRegex(
        @"^(?<who>.+?)(?:\s*(?:评论了|回复了|在《|在「|：|:))",
        RegexOptions.CultureInvariant)]
    private static partial Regex LeadingCommenterPattern();
}