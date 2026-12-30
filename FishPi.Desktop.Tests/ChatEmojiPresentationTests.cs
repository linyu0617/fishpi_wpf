using FishPi.Desktop.Helpers;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Tests;

public sealed class ChatEmojiPresentationTests
{
    [Fact]
    public void UnicodeAlias_ResolvesToTwemojiMirror()
    {
        Assert.True(EmojiAliasResolver.TryResolve("smile", out var imageUrl, out var glyph));
        Assert.False(string.IsNullOrWhiteSpace(glyph));
        Assert.Contains("jsdelivr.net", imageUrl, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/1f604.png", imageUrl, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void HuajiAlias_ResolvesToGifAsset()
    {
        Assert.True(EmojiAliasResolver.TryResolve("huaji", out var imageUrl, out _));
        Assert.Equal("https://file.fishpi.cn/vditor/latest/dist/images/emoji/huaji.gif", imageUrl);
    }

    [Fact]
    public void JsDelivrUrl_EnumeratesMirrorHosts()
    {
        var mirrors = ColoredEmojiPreview.EnumerateJsDelivrMirrorUrls(
            "https://cdn.jsdelivr.net/gh/jdecked/twemoji@15.1.0/assets/72x72/1f600.png");

        Assert.Contains("gcore.jsdelivr.net", mirrors[0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains(mirrors, url => url.Contains("cdn.jsdelivr.net", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(mirrors, url => url.Contains("fastly.jsdelivr.net", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void HallHuajiMarkdown_BecomesEmojiSegment()
    {
        var segments = ChatMessagePresentation.BuildSegments(":huaji:");
        var emoji = Assert.Single(segments);
        Assert.Equal(ChatMessageSegmentKind.Emoji, emoji.Kind);
        Assert.Contains("huaji.gif", emoji.NavigateUri, StringComparison.OrdinalIgnoreCase);
    }
}
