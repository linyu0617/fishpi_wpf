using System.Text.RegularExpressions;

namespace FishPi.Desktop.Helpers;

/// <summary>摸鱼派旧版正文末尾的「引用 + @用户」脚注（不是钉钉式顶部引用块）。</summary>
internal static partial class ChatMessageLegacyReplyFooter
{
    public static (string MainBody, string? AuthorFromFooter) StripAndResolveAuthor(string mainBody, string? replyAuthor)
    {
        if (string.IsNullOrWhiteSpace(mainBody))
        {
            return (string.Empty, replyAuthor);
        }

        var text = mainBody;
        var author = replyAuthor;

        var match = LegacyReplyFooterRegex().Match(text);
        if (match.Success)
        {
            var footer = match.Value;
            if (IsPlaceholderReplyAuthor(author))
            {
                author = TryReadMentionFromFooter(footer) ?? author;
            }

            text = text[..match.Index];
        }

        text = StripTrailingReplyMetaLines(text, ref author);
        return (CollapseExtraBlankLines(text), author);
    }

    public static bool IsPlaceholderReplyAuthor(string? name) =>
        string.IsNullOrWhiteSpace(name)
        || name.Equals("引用", StringComparison.Ordinal)
        || name.Equals("引用消息", StringComparison.Ordinal);

    public static bool IsLegacyReplyFooterText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var t = text.Trim();
        if (LegacyReplyHeadingRegex().IsMatch(t) &&
            (t.Length < 120 || MentionInTextRegex().IsMatch(t)))
        {
            return true;
        }

        var lines = t.ReplaceLineEndings("\n").Split('\n').Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
        if (lines.Length == 0)
        {
            return false;
        }

        return lines.All(IsReplyMetaLine) && lines.Any(l => MentionInTextRegex().IsMatch(l) || PlainMentionInFooterRegex().IsMatch(l));
    }

    private static string StripTrailingReplyMetaLines(string text, ref string? replyAuthor)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n').ToList();

        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
        {
            lines.RemoveAt(lines.Count - 1);
        }

        var removedFooter = false;
        while (lines.Count > 0)
        {
            var line = lines[^1].Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                lines.RemoveAt(lines.Count - 1);
                continue;
            }

            if (!IsReplyMetaLine(line))
            {
                break;
            }

            if (IsPlaceholderReplyAuthor(replyAuthor))
            {
                var fromLine = TryReadMentionFromFooter(line);
                if (!string.IsNullOrWhiteSpace(fromLine))
                {
                    replyAuthor = fromLine;
                }
            }

            lines.RemoveAt(lines.Count - 1);
            removedFooter = true;
        }

        if (!removedFooter)
        {
            return text.Trim();
        }

        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return string.Join('\n', lines);
    }

    private static bool IsReplyMetaLine(string line)
    {
        var t = line.Trim();
        if (t.Length == 0)
        {
            return true;
        }

        if (ReplyArrowRegex().IsMatch(t))
        {
            return true;
        }

        if (LegacyReplyHeadingRegex().IsMatch(t) && t.Length < 32)
        {
            return true;
        }

        if (IsStandaloneMentionFooterLine(t))
        {
            return true;
        }

        return t.Equals("引用", StringComparison.Ordinal);
    }

    private static bool IsStandaloneMentionFooterLine(string line)
    {
        var t = line.Trim();
        if (t.Length == 0)
        {
            return false;
        }

        if (MentionMarkdownInFooterRegex().IsMatch(t) && t.Length < 96)
        {
            var without = MentionMarkdownInFooterRegex().Replace(t, string.Empty);
            without = ReplyArrowRegex().Replace(without, string.Empty).Trim();
            return without.Length == 0;
        }

        if (!PlainMentionInFooterRegex().IsMatch(t) || t.Length >= 64)
        {
            return false;
        }

        var rest = PlainMentionInFooterRegex().Replace(t, string.Empty);
        rest = ReplyArrowRegex().Replace(rest, string.Empty).Trim();
        return rest.Length == 0;
    }

    private static string? TryReadMentionFromFooter(string footer)
    {
        var md = MentionMarkdownInFooterRegex().Match(footer);
        if (md.Success)
        {
            return md.Groups["label"].Value.Trim();
        }

        var plain = PlainMentionInFooterRegex().Match(footer);
        if (plain.Success)
        {
            return plain.Groups["name"].Value.Trim();
        }

        return null;
    }

    private static string CollapseExtraBlankLines(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var lines = text.ReplaceLineEndings("\n");
        return ExcessBlankLinesRegex().Replace(lines, "\n\n").Trim();
    }

    [GeneratedRegex(@"(?:\n{1,}|^)\s*(?:#{1,6}\s*)?引用\b[\s\S]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex LegacyReplyFooterRegex();

    [GeneratedRegex(@"#{1,6}\s*引用|^\s*引用\s*$", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex LegacyReplyHeadingRegex();

    [GeneratedRegex(@"@\[(?<label>[^\]]+)\]\([^)]+\)", RegexOptions.CultureInvariant)]
    private static partial Regex MentionMarkdownInFooterRegex();

    [GeneratedRegex(@"@(?<name>[A-Za-z0-9_\u4e00-\u9fff]+)", RegexOptions.CultureInvariant)]
    private static partial Regex PlainMentionInFooterRegex();

    [GeneratedRegex(@"^[\s\u21A9\u21AA\u2190\u27F2\u27F3↩↪⏎]+$", RegexOptions.CultureInvariant)]
    private static partial Regex ReplyArrowRegex();

    [GeneratedRegex(@"@\[[^\]]+\]\([^)]+\)|@[A-Za-z0-9_\u4e00-\u9fff]+", RegexOptions.CultureInvariant)]
    private static partial Regex MentionInTextRegex();

    [GeneratedRegex(@"\n{3,}", RegexOptions.CultureInvariant)]
    private static partial Regex ExcessBlankLinesRegex();
}