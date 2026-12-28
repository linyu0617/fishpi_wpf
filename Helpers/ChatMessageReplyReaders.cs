using System.Text.Json;
using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.Helpers;

internal static class ChatMessageReplyReaders
{
    private static readonly JsonSerializerOptions ReplyJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static bool TryReadReplySnapshot(JsonElement reply, out string? author, out string? body)
    {
        author = null;
        body = null;
        if (reply.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return false;
        }

        if (reply.ValueKind == JsonValueKind.Object)
        {
            author = ReadAuthor(reply);
            body = ReadBodyText(reply);
            if (body is not null || author is not null)
            {
                return true;
            }
        }

        try
        {
            var dto = reply.Deserialize<ChatMessageReplyDto>(ReplyJsonOptions);
            if (dto is null)
            {
                return false;
            }

            author = ReadAuthorFromDto(dto.Author);
            body = ReadBodyFromStrings(dto.PlainTextSummary, dto.PlainText, dto.Markdown);
            return body is not null || author is not null;
        }
        catch
        {
            return false;
        }
    }

    private static string? ReadAuthor(JsonElement reply)
    {
        if (!reply.TryGetProperty("author", out var authorEl))
        {
            return null;
        }

        if (authorEl.ValueKind == JsonValueKind.String)
        {
            var s = authorEl.GetString();
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        if (authorEl.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var key in new[] { "userNickname", "nickname", "displayName", "userName" })
        {
            if (authorEl.TryGetProperty(key, out var nameEl) &&
                nameEl.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(nameEl.GetString()))
            {
                return nameEl.GetString()!.Trim();
            }
        }

        return null;
    }

    private static string? ReadBodyText(JsonElement reply)
    {
        foreach (var key in new[]
                 {
                     "plainTextSummary", "plainText", "markdown", "content", "text", "summary", "contentHtml", "html",
                 })
        {
            if (!reply.TryGetProperty(key, out var el) || el.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            var raw = el.GetString();
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            var text = key.Contains("html", StringComparison.OrdinalIgnoreCase)
                ? ChatMessageContentReader.StripHtml(raw)
                : raw.Trim();

            var split = ChatMessageContentReader.SplitMarkdownReply(text);
            if (!string.IsNullOrWhiteSpace(split.ReplyBody))
            {
                return split.ReplyBody;
            }

            if (!string.IsNullOrWhiteSpace(split.MainBody))
            {
                return split.MainBody.Trim();
            }

            return text.Trim();
        }

        return null;
    }

    private static string? ReadAuthorFromDto(ChatAuthorDto? author) => ChatAuthorDisplay.ResolveNameOrNull(author);

    private static string? ReadBodyFromStrings(params string?[] values)
    {
        foreach (var v in values)
        {
            if (string.IsNullOrWhiteSpace(v))
            {
                continue;
            }

            return v.Trim();
        }

        return null;
    }
}