using System.Text.Json;
using System.Text.RegularExpressions;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Helpers;

public static partial class ChatMessagePresentation
{
    public static ChatMessageItemViewModel FromDto(
        ChatMessageDto message,
        IEnumerable<string?>? currentIdentityKeys = null,
        bool? forceIsOutgoing = null)
    {
        var id = message.Id ?? string.Empty;
        var createdAt = SessionListTimeFormat.FromApiCreatedAt(message.CreatedAt);
        var authorName = ResolveAuthorName(message.Author);
        var authorAccountKey = ChatMessageLayout.ResolveAuthorAccountKey(message.Author);
        var authorLoginName = ResolveAuthorLoginName(message.Author);
        var isOutgoing = forceIsOutgoing
                         ?? ChatMessageLayout.IsOutgoingMessage(message.Author, currentIdentityKeys);

        var type = message.Type?.Trim().ToLowerInvariant() ?? "text";

        return type switch
        {
            "unavailable" => CreateUnavailable(id, createdAt, authorName, authorAccountKey, authorLoginName, isOutgoing),
            "redpacket" or "red_packet" => CreateRedPacket(
                id, createdAt, authorName, authorAccountKey, authorLoginName, isOutgoing, message),
            "weather" => CreateCard(
                id, createdAt, authorName, authorAccountKey, authorLoginName, isOutgoing,
                ChatMessageDisplayKind.Weather, "天气", ExtractWeatherSummary(message)),
            "music" => CreateCard(
                id, createdAt, authorName, authorAccountKey, authorLoginName, isOutgoing,
                ChatMessageDisplayKind.Music, "音乐", ExtractMusicSummary(message)),
            _ => CreateTextMessage(id, createdAt, authorName, authorAccountKey, authorLoginName, isOutgoing, message),
        };
    }

    private static ChatMessageItemViewModel CreateUnavailable(
        string id,
        DateTimeOffset? createdAt,
        string authorName,
        string authorAccountKey,
        string? authorLoginName,
        bool isOutgoing) =>
        new(
            id,
            createdAt,
            authorName,
            authorAccountKey,
            authorLoginName,
            isOutgoing,
            ChatMessageDisplayKind.Unavailable,
            previewText: $"{authorName}：[消息暂不可读]",
            segments: new[] { new ChatMessageSegment { Kind = ChatMessageSegmentKind.Plain, Text = "[消息暂不可读]" } });

    private static ChatMessageItemViewModel CreateRedPacket(
        string id,
        DateTimeOffset? createdAt,
        string authorName,
        string authorAccountKey,
        string? authorLoginName,
        bool isOutgoing,
        ChatMessageDto message)
    {
        var snapshot = RedPacketCardReader.Read(message);
        var typeName = RedPacketRules.DisplayName(snapshot.Type);
        var preview = $"{authorName}：[{typeName}] {snapshot.Message}";
        return new ChatMessageItemViewModel(
            id,
            createdAt,
            authorName,
            authorAccountKey,
            authorLoginName,
            isOutgoing,
            ChatMessageDisplayKind.RedPacket,
            previewText: preview,
            cardTitle: typeName,
            cardDetail: snapshot.Message,
            redPacket: snapshot);
    }

    private static ChatMessageItemViewModel CreateCard(
        string id,
        DateTimeOffset? createdAt,
        string authorName,
        string authorAccountKey,
        string? authorLoginName,
        bool isOutgoing,
        ChatMessageDisplayKind kind,
        string cardTitle,
        string? cardDetail)
    {
        var preview = string.IsNullOrWhiteSpace(cardDetail)
            ? $"{authorName}：[{cardTitle}]"
            : $"{authorName}：[{cardTitle}] {cardDetail}";
        return new ChatMessageItemViewModel(
            id,
            createdAt,
            authorName,
            authorAccountKey,
            authorLoginName,
            isOutgoing,
            kind,
            previewText: preview,
            cardTitle: cardTitle,
            cardDetail: cardDetail);
    }

    private static string ResolveAuthorName(ChatAuthorDto? author) => ChatAuthorDisplay.ResolveName(author);

    private static string? ResolveAuthorLoginName(ChatAuthorDto? author) =>
        string.IsNullOrWhiteSpace(author?.UserName) ? null : author.UserName.Trim();

    private static ChatMessageItemViewModel CreateTextMessage(
        string id,
        DateTimeOffset? createdAt,
        string authorName,
        string authorAccountKey,
        string? authorLoginName,
        bool isOutgoing,
        ChatMessageDto message)
    {
        var raw = ChatMessageContentReader.GetPrimaryMarkdownOrText(message) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
        {
            raw = ChatMessageTailStrip.ReadTailDisplayText(message.Tail) ?? string.Empty;
        }

        string? replyAuthor = null;
        string? replyBody = null;

        MergeReplySnapshot(message.Reply, ref replyAuthor, ref replyBody);
        MergeReplySnapshot(message.ReplyTo, ref replyAuthor, ref replyBody);
        MergeReplySnapshot(message.QuotedMessage, ref replyAuthor, ref replyBody);

        var split = ChatMessageContentReader.SplitMarkdownReply(raw, allowLeadingQuoteBlock: true);
        if (!string.IsNullOrWhiteSpace(split.ReplyAuthor))
        {
            replyAuthor = split.ReplyAuthor;
        }

        if (!string.IsNullOrWhiteSpace(split.ReplyBody))
        {
            replyBody = split.ReplyBody;
        }

        var mainBody = split.MainBody;

        if (string.IsNullOrWhiteSpace(replyBody) &&
            ChatMessageContentReader.TryExtractReplyFromHtml(
                message.ContentHtml,
                out var htmlAuthor,
                out var htmlBody,
                out var remainingHtml))
        {
            if (!string.IsNullOrWhiteSpace(htmlAuthor))
            {
                replyAuthor ??= htmlAuthor;
            }

            replyBody = htmlBody;
            if (string.IsNullOrWhiteSpace(mainBody) ||
                !ChatMessageContentReader.ContainsImageMarkup(mainBody))
            {
                var htmlMain = ChatMessageContentReader.ToDisplayMarkdown(remainingHtml);
                if (!string.IsNullOrWhiteSpace(htmlMain) &&
                    (string.IsNullOrWhiteSpace(mainBody) ||
                     ChatMessageContentReader.ContainsImageMarkup(htmlMain)))
                {
                    mainBody = htmlMain;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(mainBody) && !string.IsNullOrWhiteSpace(replyBody))
        {
            if (string.IsNullOrWhiteSpace(replyAuthor))
            {
                mainBody = replyBody;
                replyBody = null;
            }
            else
            {
                mainBody = "[引用消息]";
            }
        }

        var mainBeforeTailStrip = mainBody;
        mainBody = ChatMessageTailStrip.Strip(mainBody, message.Tail);
        if (string.IsNullOrWhiteSpace(mainBody))
        {
            if (!string.IsNullOrWhiteSpace(mainBeforeTailStrip))
            {
                mainBody = mainBeforeTailStrip;
            }
            else if (!string.IsNullOrWhiteSpace(split.MainBody))
            {
                mainBody = split.MainBody;
            }
            else if (!string.IsNullOrWhiteSpace(raw))
            {
                mainBody = raw.Trim();
            }
        }

        var mainBeforeLegacyFooter = mainBody;
        (mainBody, replyAuthor) = ChatMessageLegacyReplyFooter.StripAndResolveAuthor(mainBody, replyAuthor);
        if (string.IsNullOrWhiteSpace(mainBody) && !string.IsNullOrWhiteSpace(mainBeforeLegacyFooter))
        {
            mainBody = mainBeforeLegacyFooter;
        }
        if (string.IsNullOrWhiteSpace(replyAuthor) && !string.IsNullOrWhiteSpace(replyBody))
        {
            replyAuthor = TryInferAuthorFromRawFooter(raw);
        }

        var segments = BuildSegments(mainBody);
        var previewBody = SimplifyMarkdown(mainBody);
        replyBody = string.IsNullOrWhiteSpace(replyBody) ? null : SimplifyMarkdown(replyBody);
        replyAuthor = string.IsNullOrWhiteSpace(replyAuthor) ? null : replyAuthor.Trim();

        if (string.IsNullOrWhiteSpace(previewBody))
        {
            previewBody = replyBody ?? string.Empty;
        }

        previewBody = previewBody.ReplaceLineEndings(" ");
        if (previewBody.Length > 500)
        {
            previewBody = previewBody[..500] + "…";
        }

        var preview = $"{authorName}：{previewBody}";
        if (string.IsNullOrWhiteSpace(previewBody.Trim()) && replyBody is not null)
        {
            preview = $"{authorName}：{replyBody.ReplaceLineEndings(" ")}";
        }

        return new ChatMessageItemViewModel(
            id,
            createdAt,
            authorName,
            authorAccountKey,
            authorLoginName,
            isOutgoing,
            ChatMessageDisplayKind.Text,
            previewText: preview,
            segments: segments,
            replyAuthor: replyAuthor,
            replyPreview: replyBody,
            clientTag: string.IsNullOrWhiteSpace(message.Client) ? null : message.Client.Trim(),
            repeatContent: mainBody);
    }

    private static string? TryInferAuthorFromRawFooter(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var (_, author) = ChatMessageLegacyReplyFooter.StripAndResolveAuthor(raw, null);
        return string.IsNullOrWhiteSpace(author) ? null : author.Trim();
    }

    private static void MergeReplySnapshot(JsonElement element, ref string? replyAuthor, ref string? replyBody)
    {
        if (element.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return;
        }

        if (!ChatMessageReplyReaders.TryReadReplySnapshot(element, out var author, out var body))
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(author))
        {
            replyAuthor = author.Trim();
        }

        if (!string.IsNullOrWhiteSpace(body))
        {
            replyBody = body;
        }
    }

    private static string? ExtractCardSummary(ChatMessageDto message, string fallback) =>
        ChatMessageFieldReaders.ReadRedPacketSummary(message.Card)
        ?? ChatMessageContentReader.ReadContentElement(message.Content)
        ?? fallback;

    private static string? ExtractMusicSummary(ChatMessageDto message) =>
        ChatMessageFieldReaders.ReadMusicSummary(message.Card) ?? ExtractCardSummary(message, "音乐消息");

    private static string? ExtractWeatherSummary(ChatMessageDto message) =>
        ChatMessageFieldReaders.ReadWeatherSummary(message.Card) ?? ExtractCardSummary(message, "天气消息");

    private static string? Coalesce(params string?[] values)
    {
        foreach (var v in values)
        {
            if (!string.IsNullOrWhiteSpace(v))
            {
                return v.Trim();
            }
        }

        return null;
    }

    private static string SimplifyMarkdown(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var s = text;
        s = ImageMarkdownRegex().Replace(s, "[图片]");
        s = EmojiAliasRegex().Replace(s, static m =>
        {
            var alias = m.Groups[1].Value;
            return EmojiAliasResolver.TryResolve(alias, out _, out var glyph) && !string.IsNullOrEmpty(glyph)
                ? glyph
                : m.Value;
        });
        s = LinkMarkdownRegex().Replace(s, "$1");
        s = BoldMarkdownRegex().Replace(s, "$1");
        s = CodeMarkdownRegex().Replace(s, "$1");
        return s.Trim();
    }

    public static IReadOnlyList<ChatMessageSegment> BuildSegments(string mainBody)
    {
        if (string.IsNullOrWhiteSpace(mainBody))
        {
            return Array.Empty<ChatMessageSegment>();
        }

        var list = new List<ChatMessageSegment>();
        var idx = 0;
        foreach (Match m in TokenRegex().Matches(mainBody))
        {
            if (m.Index > idx)
            {
                AppendPlain(list, mainBody[idx..m.Index]);
            }

            if (m.Groups["image"].Success)
            {
                var alt = m.Groups["imgalt"].Value;
                var url = m.Groups["imgurl"].Value.Trim().Trim('<', '>');
                if (ChatEmojiSegmentFactory.CreateInlineImageEmoji(alt, url) is { } inlineEmoji)
                {
                    list.Add(inlineEmoji);
                }
                else
                {
                    list.Add(new ChatMessageSegment
                    {
                        Kind = ChatMessageSegmentKind.Image,
                        Text = string.IsNullOrWhiteSpace(alt) ? "图片" : alt,
                        NavigateUri = url,
                    });
                }
            }
            else if (m.Groups["mention"].Success)
            {
                list.Add(new ChatMessageSegment
                {
                    Kind = ChatMessageSegmentKind.Mention,
                    Text = FormatMentionDisplayText(m.Groups["mention"].Value),
                });
            }
            else if (m.Groups["link"].Success)
            {
                var label = m.Groups["linklabel"].Value;
                var url = m.Groups["linkurl"].Value;
                var isBreeze = url.Contains("breezemoon", StringComparison.OrdinalIgnoreCase);
                list.Add(new ChatMessageSegment
                {
                    Kind = isBreeze ? ChatMessageSegmentKind.BreezemoonLink : ChatMessageSegmentKind.Link,
                    Text = string.IsNullOrWhiteSpace(label) ? url : label,
                    NavigateUri = url,
                });
            }
            else if (m.Groups["emoji"].Success)
            {
                var alias = m.Groups["emojialias"].Value;
                if (ChatEmojiSegmentFactory.CreateAliasSegment(alias) is { } segment)
                {
                    list.Add(segment);
                }
                else
                {
                    AppendPlain(list, m.Value);
                }
            }
            else if (m.Groups["at"].Success)
            {
                list.Add(new ChatMessageSegment
                {
                    Kind = ChatMessageSegmentKind.Mention,
                    Text = FormatMentionDisplayText(m.Groups["at"].Value),
                });
            }

            idx = m.Index + m.Length;
        }

        if (idx < mainBody.Length)
        {
            AppendPlain(list, mainBody[idx..]);
        }

        return list.Count == 0
            ? new[] { new ChatMessageSegment { Kind = ChatMessageSegmentKind.Plain, Text = mainBody } }
            : list;
    }

    private static void AppendPlain(List<ChatMessageSegment> list, string chunk) =>
        ChatEmojiSegmentFactory.AppendPlainWithEmoji(list, chunk);

    [GeneratedRegex(@"!\[[^\]]*\]\([^)]+\)", RegexOptions.CultureInvariant)]
    private static partial Regex ImageMarkdownRegex();

    [GeneratedRegex(@"\[([^\]]+)\]\(([^)]+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex LinkMarkdownRegex();

    [GeneratedRegex(@"\*\*([^*]+)\*\*", RegexOptions.CultureInvariant)]
    private static partial Regex BoldMarkdownRegex();

    [GeneratedRegex(@"`([^`]+)`", RegexOptions.CultureInvariant)]
    private static partial Regex CodeMarkdownRegex();

    [GeneratedRegex(
        @"(?<image>!\[(?<imgalt>[^\]]*)\]\(\s*<?(?<imgurl>[^>\s)]+)>?(?:\s+(?:""[^""]*""|'[^']*'))?\s*\))|(?<mention>@\[[^\]]+\]\([^)]+\))|(?<link>\[(?<linklabel>[^\]]+)\]\((?<linkurl>[^)]+)\))|(?<emoji>:(?<emojialias>[^:\s\x00-\x1f]{1,64}):)|(?<at>@[A-Za-z0-9_.\u4e00-\u9fff-]+)",
        RegexOptions.CultureInvariant)]
    private static partial Regex TokenRegex();

    [GeneratedRegex(@":([^:\s\x00-\x1f]{1,64}):", RegexOptions.CultureInvariant)]
    private static partial Regex EmojiAliasRegex();

    [GeneratedRegex(@"^@\[(?<label>[^\]]+)\]\([^)]*\)$", RegexOptions.CultureInvariant)]
    private static partial Regex MentionMarkdownTokenRegex();

    private static string FormatMentionDisplayText(string token)
    {
        var labeled = MentionMarkdownTokenRegex().Match(token);
        if (labeled.Success)
        {
            return "@" + labeled.Groups["label"].Value;
        }

        return token.StartsWith('@') ? token : "@" + token;
    }
}