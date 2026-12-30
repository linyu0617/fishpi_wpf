using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.Helpers;

internal static partial class ChatMessageContentReader
{
    public static string? GetPrimaryMarkdownOrText(ChatMessageDto message)
    {
        foreach (var candidate in new[]
                 {
                     ReadMarkdownPreferringContent(message.Content),
                     message.Md,
                     message.Markdown,
                 })
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            return NormalizeBody(candidate);
        }

        if (!string.IsNullOrWhiteSpace(message.ContentHtml))
        {
            return ToDisplayMarkdown(message.ContentHtml);
        }

        return null;
    }

    public static string NormalizeBody(string text)
    {
        var trimmed = text.Trim();
        return LooksLikeHtml(trimmed) ? ToDisplayMarkdown(trimmed) : trimmed;
    }

    public static string ToDisplayMarkdown(string? htmlOrText)
    {
        if (string.IsNullOrWhiteSpace(htmlOrText))
        {
            return string.Empty;
        }

        var withImages = HtmlImgTagRegex().Replace(htmlOrText, static match =>
        {
            var tag = match.Value;
            var url = ReadHtmlAttribute(tag, "src") ?? ReadHtmlAttribute(tag, "data-src");
            if (string.IsNullOrWhiteSpace(url))
            {
                return string.Empty;
            }

            var alt = ReadHtmlAttribute(tag, "alt");
            if (string.IsNullOrWhiteSpace(alt))
            {
                alt = "图片";
            }

            return $"![{alt}]({url.Trim()})";
        });

        return StripHtml(withImages);
    }

    public static bool ContainsImageMarkup(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        return text.Contains("![", StringComparison.Ordinal) ||
               text.Contains("<img", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeHtml(string text) =>
        text.Contains("<img", StringComparison.OrdinalIgnoreCase) ||
        text.Contains("<p", StringComparison.OrdinalIgnoreCase) ||
        text.Contains("<br", StringComparison.OrdinalIgnoreCase) ||
        text.Contains("<div", StringComparison.OrdinalIgnoreCase) ||
        text.TrimStart().StartsWith('<');

    private static string? ReadHtmlAttribute(string tag, string name)
    {
        var pattern = $@"\b{Regex.Escape(name)}\s*=\s*(?:""(?<v>[^""]*)""|'(?<v2>[^']*)'|(?<v3>[^\s>]+))";
        var match = Regex.Match(tag, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            return null;
        }

        foreach (var groupName in new[] { "v", "v2", "v3" })
        {
            var value = match.Groups[groupName].Value;
            if (!string.IsNullOrWhiteSpace(value))
            {
                return DecodeBasicEntities(value.Trim());
            }
        }

        return null;
    }

    public static string? ReadContentElement(JsonElement content) => ReadMarkdownPreferringContent(content);

    public static string? ReadMarkdownPreferringContent(JsonElement content)
    {
        if (content.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        if (content.ValueKind == JsonValueKind.String)
        {
            var s = content.GetString();
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        if (content.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var key in new[] { "markdown", "md", "content", "text", "msg", "plainText", "plainTextSummary", "html", "title", "description" })
        {
            if (!content.TryGetProperty(key, out var el) || el.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            var v = el.GetString();
            if (string.IsNullOrWhiteSpace(v))
            {
                continue;
            }

            return key.Equals("html", StringComparison.OrdinalIgnoreCase)
                ? ToDisplayMarkdown(v)
                : v.Trim();
        }

        return null;
    }

    public static bool TryExtractReplyFromHtml(string? html, out string? author, out string? body, out string remainingHtml)
    {
        author = null;
        body = null;
        remainingHtml = html ?? string.Empty;
        if (string.IsNullOrWhiteSpace(html))
        {
            return false;
        }

        var match = HtmlBlockquoteRegex().Match(html);
        if (!match.Success)
        {
            match = HtmlReplyDivRegex().Match(html);
        }

        if (!match.Success)
        {
            return false;
        }

        var quoteText = StripHtml(match.Groups[1].Value).Trim();
        (author, body) = ParseQuoteAuthorLine(quoteText);
        if (string.IsNullOrWhiteSpace(body) && !string.IsNullOrWhiteSpace(quoteText))
        {
            body = quoteText;
        }

        remainingHtml = (html[..match.Index] + html[(match.Index + match.Length)..]).Trim();
        return !string.IsNullOrWhiteSpace(body);
    }

    public static string StripHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var s = html;
        s = HtmlCommentRegex().Replace(s, string.Empty);
        s = s.Replace("<br>", "\n", StringComparison.OrdinalIgnoreCase)
            .Replace("<br/>", "\n", StringComparison.OrdinalIgnoreCase)
            .Replace("<br />", "\n", StringComparison.OrdinalIgnoreCase)
            .Replace("</p>", "\n", StringComparison.OrdinalIgnoreCase);
        s = HtmlTagRegex().Replace(s, string.Empty);
        return DecodeBasicEntities(s).Trim();
    }

    public static (string? ReplyAuthor, string? ReplyBody, string MainBody) SplitMarkdownReply(
        string? markdown,
        bool allowLeadingQuoteBlock = true)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return (null, null, string.Empty);
        }

        if (!allowLeadingQuoteBlock)
        {
            return (null, null, markdown.Trim());
        }

        var lines = markdown.ReplaceLineEndings("\n").Split('\n');
        var quoteLines = new List<string>();
        var bodyLines = new List<string>();
        var inQuote = true;

        foreach (var line in lines)
        {
            var trimmed = line.TrimStart();
            if (inQuote && trimmed.StartsWith('>'))
            {
                quoteLines.Add(trimmed.TrimStart('>').TrimStart());
                continue;
            }

            inQuote = false;
            bodyLines.Add(line);
        }

        while (bodyLines.Count > 0 && string.IsNullOrWhiteSpace(bodyLines[0]))
        {
            bodyLines.RemoveAt(0);
        }

        var main = string.Join('\n', bodyLines).Trim();
        if (quoteLines.Count == 0)
        {
            return (null, null, main);
        }

        var quoteText = string.Join('\n', quoteLines).Trim();
        var (replyAuthor, replyBody) = ParseQuoteAuthorLine(quoteText);
        return (replyAuthor, replyBody, main);
    }

    private static (string? Author, string Body) ParseQuoteAuthorLine(string quoteText)
    {
        var firstLineEnd = quoteText.IndexOf('\n');
        var firstLine = (firstLineEnd < 0 ? quoteText : quoteText[..firstLineEnd]).Trim();
        var following = firstLineEnd < 0 ? string.Empty : quoteText[(firstLineEnd + 1)..];

        if (TryParseQuotedAuthorLine(firstLine, out var author, out var firstRest) &&
            !ChatMessageLegacyReplyFooter.IsPlaceholderReplyAuthor(author))
        {
            var body = firstRest;
            if (!string.IsNullOrWhiteSpace(following))
            {
                body = string.IsNullOrWhiteSpace(body) ? following.Trim() : body + "\n" + following.Trim();
            }

            return (author, body.Trim());
        }

        return (null, quoteText);
    }

    private static bool TryParseQuotedAuthorLine(string line, out string author, out string rest)
    {
        author = string.Empty;
        rest = string.Empty;

        var mention = ReplyMentionAuthorRegex().Match(line);
        if (mention.Success)
        {
            author = mention.Groups["label"].Value.Trim();
            rest = mention.Groups["rest"].Value.Trim();
            return !string.IsNullOrWhiteSpace(author);
        }

        var withColon = ReplyAuthorLineRegex().Match(line);
        if (withColon.Success)
        {
            author = withColon.Groups["name"].Value.Trim();
            rest = withColon.Groups["rest"].Value.Trim();
            return !string.IsNullOrWhiteSpace(author);
        }

        if (line.TrimStart().StartsWith('@'))
        {
            var loose = ReplyAuthorLooseRegex().Match(line);
            if (loose.Success)
            {
                author = loose.Groups["name"].Value.Trim();
                rest = loose.Groups["rest"].Value.Trim();
                return !string.IsNullOrWhiteSpace(author);
            }
        }

        return false;
    }

    private static string DecodeBasicEntities(string s)
    {
        return s
            .Replace("&nbsp;", " ", StringComparison.OrdinalIgnoreCase)
            .Replace("&lt;", "<", StringComparison.OrdinalIgnoreCase)
            .Replace("&gt;", ">", StringComparison.OrdinalIgnoreCase)
            .Replace("&amp;", "&", StringComparison.OrdinalIgnoreCase)
            .Replace("&quot;", "\"", StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex(@"<!--[\s\S]*?-->", RegexOptions.CultureInvariant)]
    private static partial Regex HtmlCommentRegex();

    [GeneratedRegex("<[^>]+>", RegexOptions.CultureInvariant)]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"^@?(?<name>[^\s:：]+)\s*[:：]\s*(?<rest>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex ReplyAuthorLineRegex();

    [GeneratedRegex(
        @"^@(?<name>[A-Za-z0-9_\u4e00-\u9fff.]+)\s+(?<rest>.+)$",
        RegexOptions.CultureInvariant)]
    private static partial Regex ReplyAuthorLooseRegex();

    [GeneratedRegex(
        @"^@\[(?<label>[^\]]+)\]\([^)]*\)\s*[:：]?\s*(?<rest>.*)$",
        RegexOptions.CultureInvariant)]
    private static partial Regex ReplyMentionAuthorRegex();

    [GeneratedRegex(@"<img\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HtmlImgTagRegex();

    [GeneratedRegex(@"<blockquote\b[^>]*>([\s\S]*?)</blockquote>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HtmlBlockquoteRegex();

    [GeneratedRegex(
        @"<div\b[^>]*\bclass=""[^""]*(?:reply|quote|reference)[^""]*""[^>]*>([\s\S]*?)</div>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HtmlReplyDivRegex();

    [GeneratedRegex(@"<cite\b[^>]*>([\s\S]*?)</cite>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HtmlCiteReplyRegex();

}