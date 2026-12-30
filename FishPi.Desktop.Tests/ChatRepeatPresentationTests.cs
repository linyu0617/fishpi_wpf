using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.ViewModels;
using FishPi.Desktop.Views.Controls;

namespace FishPi.Desktop.Tests;

public sealed class ChatRepeatPresentationTests
{
    [Fact]
    public void IncomingText_CanRepeatWithOriginalMarkdown()
    {
        var dto = new ChatMessageDto
        {
            Id = "1",
            Type = "text",
            Content = JsonSerializer.SerializeToElement("来一张 ![图](https://file.fishpi.cn/a.png)"),
            Author = new ChatAuthorDto { UserName = "alice", UserNickname = "爱丽丝" },
        };

        var item = ChatMessagePresentation.FromDto(dto, ["bob"]);
        Assert.True(item.CanRepeat);
        Assert.True(item.CanQuote);
        Assert.Equal("来一张 ![图](https://file.fishpi.cn/a.png)", item.RepeatContent);
    }

    [Fact]
    public void OutgoingText_CannotRepeat()
    {
        var dto = new ChatMessageDto
        {
            Id = "2",
            Type = "text",
            Content = JsonSerializer.SerializeToElement("自己发的"),
            Author = new ChatAuthorDto { UserName = "bob", UserNickname = "鲍勃" },
        };

        var item = ChatMessagePresentation.FromDto(dto, ["bob"]);
        Assert.True(item.IsOutgoing);
        Assert.False(item.CanRepeat);
        Assert.True(item.CanQuote);
    }

    [Fact]
    public void RedPacket_CannotRepeat()
    {
        var item = new ChatMessageItemViewModel(
            messageId: "rp",
            createdAt: DateTimeOffset.Now,
            authorName: "爱丽丝",
            authorAccountKey: "alice",
            authorLoginName: "alice",
            isOutgoing: false,
            kind: ChatMessageDisplayKind.RedPacket,
            previewText: "红包",
            repeatContent: "红包");

        Assert.False(item.CanRepeat);
    }

    [Fact]
    public void IncomingBubble_ShowsRepeatButton()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            Window? window = null;
            try
            {
                var item = ChatMessagePresentation.FromDto(
                    new ChatMessageDto
                    {
                        Id = "3",
                        Type = "text",
                        Content = JsonSerializer.SerializeToElement("复读我"),
                        Author = new ChatAuthorDto { UserName = "alice", UserNickname = "爱丽丝" },
                    },
                    ["bob"]);
                var bubble = new ChatMessageBubble { DataContext = item };
                window = new Window
                {
                    Content = bubble,
                    Width = 480,
                    Height = 160,
                    ShowInTaskbar = false,
                    WindowStyle = WindowStyle.None,
                    ShowActivated = false,
                };
                window.Show();
                window.UpdateLayout();

                var button = Assert.IsType<Button>(bubble.FindName("RepeatChatMessageButton"));
                Assert.Equal(Visibility.Visible, button.Visibility);
                Assert.NotNull(bubble.FindName("QuoteChatMessageButton"));
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                window?.Close();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(error);
    }
}
