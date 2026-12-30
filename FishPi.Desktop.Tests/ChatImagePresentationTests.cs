using System.Text.Json;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Models.Messages;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Tests;

public sealed class ChatImagePresentationTests
{
    [Fact]
    public void HallMarkdownImage_BecomesImageSegment()
    {
        var dto = new ChatMessageDto
        {
            Id = "1",
            Type = "text",
            Content = JsonSerializer.SerializeToElement("![截图](https://file.fishpi.cn/a.png)"),
            Author = new ChatAuthorDto { UserName = "alice", UserNickname = "爱丽丝" },
        };

        var item = ChatMessagePresentation.FromDto(dto, ["bob"]);
        var image = Assert.Single(item.Segments, s => s.Kind == ChatMessageSegmentKind.Image);
        Assert.Equal("https://file.fishpi.cn/a.png", image.NavigateUri);
    }

    [Fact]
    public void HallHtmlOnlyImage_IsRecoveredFromContentHtml()
    {
        var dto = new ChatMessageDto
        {
            Id = "2",
            Type = "text",
            ContentHtml = """<p><img src="https://file.fishpi.cn/b.png" alt="图"></p>""",
            Author = new ChatAuthorDto { UserName = "alice" },
        };

        var item = ChatMessagePresentation.FromDto(dto, ["bob"]);
        var image = Assert.Single(item.Segments, s => s.Kind == ChatMessageSegmentKind.Image);
        Assert.Equal("https://file.fishpi.cn/b.png", image.NavigateUri);
    }

    [Fact]
    public void HallReplyHtml_DoesNotStripMarkdownImage()
    {
        var dto = new ChatMessageDto
        {
            Id = "3",
            Type = "text",
            Content = JsonSerializer.SerializeToElement("![图](https://file.fishpi.cn/c.png)"),
            ContentHtml =
                """
                <blockquote><p>引用原文</p></blockquote>
                <p><img src="https://file.fishpi.cn/c.png" alt="图"></p>
                """,
            Author = new ChatAuthorDto { UserName = "alice" },
        };

        var item = ChatMessagePresentation.FromDto(dto, ["bob"]);
        var image = Assert.Single(item.Segments, s => s.Kind == ChatMessageSegmentKind.Image);
        Assert.Equal("https://file.fishpi.cn/c.png", image.NavigateUri);
    }

    [Fact]
    public void PrivateMessage_UsesMarkdownInsteadOfPreview()
    {
        var message = new PrivateMessageDto
        {
            Id = "4",
            Content = "![私信图](https://file.fishpi.cn/d.png)",
            Preview = "[图片]",
            FromMe = false,
            SenderId = "peer-1",
        };

        var item = PrivateMessagePresentation.ToItemViewModel(
            message,
            peerProfile: null,
            currentIdentityKeys: ["me"],
            currentUserId: "me",
            peerId: "peer-1");

        var image = Assert.Single(item.Segments, s => s.Kind == ChatMessageSegmentKind.Image);
        Assert.Equal("https://file.fishpi.cn/d.png", image.NavigateUri);
    }
}
