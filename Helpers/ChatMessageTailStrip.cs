using System.Text.Json;

namespace FishPi.Desktop.Helpers;

internal static class ChatMessageTailStrip
{
    public static string Strip(string? body, JsonElement tailElement)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return string.Empty;
        }

        var result = body;
        var tailText = ReadTailText(tailElement);
        if (!string.IsNullOrWhiteSpace(tailText))
        {
            result = StripKnownTailText(result, tailText);
        }

        result = StripTrailingMarkdownBlockquotes(result);
        return result.TrimEnd();
    }

    /// <summary>去掉正文开头无昵称的 Markdown 引用行（多为小尾巴，不是钉钉式引用）。</summary>
    public static string StripLeadingUnnamedBlockquotes(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return string.Empty;
        }

        var lines = body.ReplaceLineEndings("\n").Split('\n').ToList();

        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[0]))
        {
            lines.RemoveAt(0);
        }

        while (lines.Count > 0)
        {
            var trimmed = lines[0].TrimStart();
            if (trimmed.Length == 0)
            {
                lines.RemoveAt(0);
                continue;
            }

            if (!trimmed.StartsWith('>'))
            {
                break;
            }

            lines.RemoveAt(0);
        }

        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[0]))
        {
            lines.RemoveAt(0);
        }

        return string.Join('\n', lines).TrimEnd();
    }

    private static string? ReadTailText(JsonElement tail)
    {
        if (tail.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        if (tail.ValueKind == JsonValueKind.String)
        {
            var s = tail.GetString();
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        if (tail.ValueKind == JsonValueKind.Object &&
            tail.TryGetProperty("text", out var textEl) &&
            textEl.ValueKind == JsonValueKind.String)
        {
            var t = textEl.GetString();
            return string.IsNullOrWhiteSpace(t) ? null : t.Trim();
        }

        return null;
    }

    public static string? ReadTailDisplayText(JsonElement tail) => ReadTailText(tail);

    private static string StripKnownTailText(string body, string tailText)
    {
        var b = body.TrimEnd();
        var t = tailText.Trim();

        if (string.Equals(b.Trim(), t, StringComparison.Ordinal))
        {
            return b;
        }

        while (true)
        {
            if (b.EndsWith(t, StringComparison.Ordinal))
            {
                b = b[..^t.Length].TrimEnd();
                continue;
            }

            var lastNl = b.LastIndexOf('\n');
            var lastLine = lastNl < 0 ? b : b[(lastNl + 1)..];
            if (lastLine.Trim() == t)
            {
                b = lastNl < 0 ? string.Empty : b[..lastNl].TrimEnd();
                continue;
            }

            break;
        }

        return b;
    }

    /// <summary>去掉正文末尾的 Markdown 引用块（活跃度徽章等小尾巴常追加在此）。</summary>
    private static string StripTrailingMarkdownBlockquotes(string markdown)
    {
        var lines = markdown.ReplaceLineEndings("\n").Split('\n').ToList();

        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
        {
            lines.RemoveAt(lines.Count - 1);
        }

        while (lines.Count > 0)
        {
            var trimmed = lines[^1].TrimStart();
            if (trimmed.Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
                continue;
            }

            if (!trimmed.StartsWith('>'))
            {
                break;
            }

            lines.RemoveAt(lines.Count - 1);
        }

        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return string.Join('\n', lines);
    }
}