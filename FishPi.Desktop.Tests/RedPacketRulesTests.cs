using FishPi.Desktop.Helpers;

namespace FishPi.Desktop.Tests;

public sealed class RedPacketRulesTests
{
    [Fact]
    public void SanitizeMessage_KeepsAllowedCharsAndCapsLength()
    {
        var sanitized = RedPacketRules.SanitizeMessage("恭喜发财，大吉大利!!! extra-more");
        Assert.Equal(20, sanitized.Length);
        Assert.StartsWith("恭喜发财，大吉大利!!!", sanitized);
    }

    [Fact]
    public void SanitizeMessage_DropsUnsupportedChars()
    {
        Assert.Equal("红包测试", RedPacketRules.SanitizeMessage("红包@#测试"));
    }

    [Theory]
    [InlineData("random", 32, 1, true)]
    [InlineData("average", 100, 2, true)]
    [InlineData("specify", 32, 0, true)]
    [InlineData("heartbeat", 64, 5, true)]
    [InlineData("heartbeat", 64, 4, false)]
    [InlineData("random", 31, 1, false)]
    [InlineData("rockPaperScissors", 256, 1, true)]
    [InlineData("rockPaperScissors", 255, 1, false)]
    public void ValidateCreate_OrdinaryAndHeartbeat(string type, int money, int count, bool expectedOk)
    {
        IReadOnlyList<string>? recipients = type == "specify" ? ["1001"] : null;
        var risk = type is "heartbeat" or "rockPaperScissors";
        int? gesture = type == "rockPaperScissors" ? 0 : null;
        var error = RedPacketRules.ValidateCreate(type, money, count, recipients, "一起摸鱼", risk, gesture);
        Assert.Equal(expectedOk, error is null);
    }

    [Fact]
    public void ValidateCreate_HeartbeatRequiresRiskAcceptance()
    {
        var error = RedPacketRules.ValidateCreate("heartbeat", 64, 5, null, "心跳一下", riskAccepted: false);
        Assert.Equal("发送心跳红包前须确认可能扣除积分的风险。", error);
    }

    [Fact]
    public void EstimateSettlement_AverageUsesPerPacketAmount()
    {
        var settlement = RedPacketRules.EstimateSettlement("average", 100, 2, 0);
        Assert.Equal(200, settlement.Principal);
        Assert.Equal(194, settlement.Pool);
        Assert.Equal(6, settlement.Tax);
    }

    [Fact]
    public void EstimateSettlement_SpecifyUsesOnePercentTax()
    {
        var settlement = RedPacketRules.EstimateSettlement("specify", 100, 0, 1);
        Assert.Equal(100, settlement.Principal);
        Assert.Equal(99, settlement.Pool);
        Assert.Equal(1, settlement.Tax);
    }

    [Fact]
    public void ValidateCreate_SpecifyAllowsOnlyOneRecipient()
    {
        Assert.Null(RedPacketRules.ValidateCreate("specify", 32, 0, ["1001"], "专属", false));
        Assert.Equal(
            "专属红包一次只能发给一个人。",
            RedPacketRules.ValidateCreate("specify", 32, 0, ["1001", "1002"], "专属", false));
    }

    [Fact]
    public void ValidateCreate_RockPaperScissorsRequiresGestureAndRisk()
    {
        Assert.Equal(
            "发送猜拳红包前须先出拳。",
            RedPacketRules.ValidateCreate("rockPaperScissors", 256, 1, null, "猜拳", true));
        Assert.Equal(
            "发送猜拳红包前须确认可能扣除积分的风险。",
            RedPacketRules.ValidateCreate("rockPaperScissors", 256, 1, null, "猜拳", false, 1));
    }

    [Theory]
    [InlineData("win", false, true, "你赢了")]
    [InlineData("lose", false, true, "你输了")]
    [InlineData("tie", false, true, "平局")]
    [InlineData("win", true, false, "对方获胜")]
    [InlineData("lose", true, false, "你守住了")]
    [InlineData("win", false, false, "领取者获胜")]
    [InlineData("lose", false, false, "领取者落败")]
    public void OutcomeHeadline_DependsOnViewer(string outcome, bool viewerIsSender, bool viewerClaimed, string expected)
    {
        Assert.Equal(expected, RedPacketRules.OutcomeHeadline(outcome, viewerIsSender, viewerClaimed));
    }

    [Theory]
    [InlineData(217, "win", 217)]
    [InlineData(217, "lose", -217)]
    [InlineData(-217, "lose", -217)]
    [InlineData(217, "tie", 0)]
    public void SignedClaimerAmount_FollowsOutcome(int amount, string outcome, int expected)
    {
        Assert.Equal(expected, RedPacketRules.SignedClaimerAmount(amount, outcome));
    }

    [Fact]
    public void EstimateSettlement_RockPaperScissorsUsesFifteenPercentTax()
    {
        var settlement = RedPacketRules.EstimateSettlement("rockPaperScissors", 256, 1, 0);
        Assert.Equal(256, settlement.Principal);
        Assert.Equal(217, settlement.Pool);
        Assert.Equal(39, settlement.Tax);
    }
}
