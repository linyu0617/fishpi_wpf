using System.Globalization;
using System.Text.RegularExpressions;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Helpers;

internal static partial class ChatEmojiSegmentFactory
{
    public static void AppendPlainWithEmoji(List<ChatMessageSegment> list, string chunk)
    {
        if (string.IsNullOrEmpty(chunk))
        {
            return;
        }

        var lines = chunk.Split('\n');
        for (var lineIndex = 0; lineIndex < lines.Length; lineIndex++)
        {
            if (lineIndex > 0)
            {
                list.Add(new ChatMessageSegment { Kind = ChatMessageSegmentKind.Plain, Text = Environment.NewLine });
            }

            var line = lines[lineIndex];
            if (line.Length == 0)
            {
                continue;
            }

            AppendLineWithEmoji(list, line);
        }
    }

    public static ChatMessageSegment? CreateAliasSegment(string alias)
    {
        if (!EmojiAliasResolver.TryResolve(alias, out var imageUrl, out var glyph))
        {
            return null;
        }

        var twemoji = string.IsNullOrWhiteSpace(glyph) ? null : ColoredEmojiPreview.TryGetTwemojiUrl(glyph);
        return new ChatMessageSegment
        {
            Kind = ChatMessageSegmentKind.Emoji,
            Text = glyph ?? $":{alias}:",
            NavigateUri = imageUrl ?? twemoji,
        };
    }

    public static ChatMessageSegment? CreateInlineImageEmoji(string alt, string url)
    {
        if (!IsInlineEmojiImageUrl(url))
        {
            return null;
        }

        return new ChatMessageSegment
        {
            Kind = ChatMessageSegmentKind.Emoji,
            Text = string.IsNullOrWhiteSpace(alt) ? "表情" : alt.Trim(),
            NavigateUri = url.Trim(),
        };
    }

    public static bool IsInlineEmojiImageUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        return url.Contains("/emoji/", StringComparison.OrdinalIgnoreCase) ||
               url.Contains("twemoji", StringComparison.OrdinalIgnoreCase);
    }

    private static void AppendLineWithEmoji(List<ChatMessageSegment> list, string line)
    {
        var cursor = 0;
        foreach (Match match in PlainEmojiAliasRegex().Matches(line))
        {
            if (match.Index > cursor)
            {
                AppendGraphemes(list, line[cursor..match.Index]);
            }

            AddAliasEmoji(list, match.Groups["emojialias"].Value);
            cursor = match.Index + match.Length;
        }

        if (cursor < line.Length)
        {
            AppendGraphemes(list, line[cursor..]);
        }
    }

    private static void AppendGraphemes(List<ChatMessageSegment> list, string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            var element = enumerator.GetTextElement();
            if (ColoredEmojiPreview.IsEmojiGrapheme(element))
            {
                AddUnicodeEmoji(list, element);
            }
            else
            {
                AddPlainText(list, element);
            }
        }
    }

    private static void AddAliasEmoji(List<ChatMessageSegment> list, string alias)
    {
        if (CreateAliasSegment(alias) is { } segment)
        {
            list.Add(segment);
            return;
        }

        AddPlainText(list, $":{alias}:");
    }

    private static void AddUnicodeEmoji(List<ChatMessageSegment> list, string emoji)
    {
        list.Add(new ChatMessageSegment
        {
            Kind = ChatMessageSegmentKind.Emoji,
            Text = emoji,
            NavigateUri = ColoredEmojiPreview.TryGetTwemojiUrl(emoji),
        });
    }

    private static void AddPlainText(List<ChatMessageSegment> list, string text)
    {
        if (text.Length > 0)
        {
            list.Add(new ChatMessageSegment { Kind = ChatMessageSegmentKind.Plain, Text = text });
        }
    }

    [GeneratedRegex(@":(?<emojialias>[^:\s\x00-\x1f]{1,64}):", RegexOptions.CultureInvariant)]
    private static partial Regex PlainEmojiAliasRegex();
}