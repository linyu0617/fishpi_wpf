using System.Text.Json;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Tests;

public sealed class RedPacketPresentationTests
{
    [Fact]
    public void CardReader_ReadsHallRedPacketFields()
    {
        using var doc = JsonDocument.Parse(
            """
            {"type":"random","message":"一起摸鱼","money":256,"count":10,"got":2,"redPacketSkinId":"classic"}
            """);
        var dto = new ChatMessageDto
        {
            Id = "1782119519493",
            Type = "redPacket",
            Card = doc.RootElement.Clone(),
        };

        var snapshot = RedPacketCardReader.Read(dto);
        Assert.Equal("random", snapshot.Type);
        Assert.Equal("一起摸鱼", snapshot.Message);
        Assert.Equal(256, snapshot.Money);
        Assert.Equal(10, snapshot.Count);
        Assert.Equal(2, snapshot.Got);
    }

    [Fact]
    public void CardReader_ReadsRockPaperScissorsPoolPoints()
    {
        using var doc = JsonDocument.Parse(
            """
            {"type":"rockPaperScissors","message":"来猜拳","money":256,"poolPoints":217,"count":1,"got":0}
            """);
        var dto = new ChatMessageDto
        {
            Id = "3",
            Type = "redPacket",
            Card = doc.RootElement.Clone(),
        };

        var snapshot = RedPacketCardReader.Read(dto);
        Assert.Equal(256, snapshot.Money);
        Assert.Equal(217, snapshot.PoolPoints);
        Assert.Equal("本局 217 积分", RedPacketRules.FormatRockPaperScissorsStake(snapshot.PoolPoints, snapshot.Money));
    }

    [Fact]
    public void Presentation_BuildsDingTalkReadyRedPacketItem()
    {
        using var doc = JsonDocument.Parse(
            """
            {"type":"heartbeat","message":"心跳一下","money":128,"count":5,"got":5}
            """);
        var dto = new ChatMessageDto
        {
            Id = "1",
            Type = "redPacket",
            Card = doc.RootElement.Clone(),
            Author = new ChatAuthorDto { UserName = "alice", UserNickname = "爱丽丝" },
        };

        var item = ChatMessagePresentation.FromDto(dto, ["bob"]);
        Assert.Equal(ChatMessageDisplayKind.RedPacket, item.Kind);
        Assert.True(item.IsRedPacketKind);
        Assert.False(item.IsGenericCardKind);
        Assert.Equal("心跳一下", item.RedPacketMessage);
        Assert.Equal("心跳红包", item.RedPacketTypeName);
        Assert.Equal("已被领完", item.RedPacketFooterText);
        Assert.True(item.IsRedPacketMuted);
        Assert.Contains("[心跳红包]", item.DisplayText);
        Assert.Equal("心", item.RedPacketGlyph);
        Assert.Same(RedPacketSkin.Heartbeat.MutedGradient, item.RedPacketBubbleBrush);
    }

    [Fact]
    public void Presentation_RockPaperScissorsShowsGestureHintForOthers()
    {
        using var doc = JsonDocument.Parse(
            """
            {"type":"rockPaperScissors","message":"石头剪刀布！","money":256,"count":1,"got":0}
            """);
        var dto = new ChatMessageDto
        {
            Id = "2",
            Type = "redPacket",
            Card = doc.RootElement.Clone(),
            Author = new ChatAuthorDto { UserName = "alice", UserNickname = "爱丽丝" },
        };

        var item = ChatMessagePresentation.FromDto(dto, ["bob"]);
        Assert.True(item.ShowRockPaperScissorsGestures);
        Assert.Equal("点右侧出拳领取", item.RedPacketFooterText);
        Assert.Equal("本局 256 积分", item.RedPacketStakeText);
        Assert.Equal(328, item.RedPacketCardWidth);
    }

    [Theory]
    [InlineData("random", "拼")]
    [InlineData("average", "普")]
    [InlineData("specify", "专")]
    [InlineData("heartbeat", "心")]
    [InlineData("rockPaperScissors", "拳")]
    public void Skin_UsesDistinctGlyphPerType(string type, string glyph)
    {
        Assert.Equal(glyph, RedPacketSkin.For(type).Glyph);
    }

    [Fact]
    public void RecipientLabel_PutsNicknameBeforeUserName()
    {
        var recipient = new RedPacketRecipient
        {
            Id = "1",
            UserName = "alice",
            DisplayName = "爱丽丝",
        };

        Assert.Equal("爱丽丝  alice", recipient.ListLabel);
    }

    [Fact]
    public void Skin_UsesDistinctCardColorPerType()
    {
        var colors = new[]
        {
            RedPacketSkin.Random.Card,
            RedPacketSkin.Average.Card,
            RedPacketSkin.Specify.Card,
            RedPacketSkin.Heartbeat.Card,
            RedPacketSkin.RockPaperScissors.Card,
        };

        Assert.Equal(colors.Length, colors.Distinct().Count());
    }

    [Theory]
    [InlineData("random")]
    [InlineData("average")]
    [InlineData("specify")]
    [InlineData("heartbeat")]
    [InlineData("rockPaperScissors")]
    public void Skin_MutedColorIsMoreGrayThanCard(string type)
    {
        var skin = RedPacketSkin.For(type);
        Assert.True(Saturation(skin.Muted) < Saturation(skin.Card) * 0.45);
    }

    private static double Saturation(System.Windows.Media.Color color)
    {
        var max = Math.Max(color.R, Math.Max(color.G, color.B));
        var min = Math.Min(color.R, Math.Min(color.G, color.B));
        return max == 0 ? 0 : (max - min) / (double)max;
    }
}
