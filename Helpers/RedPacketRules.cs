using System.Globalization;
using System.Text;

namespace FishPi.Desktop.Helpers;

public static class RedPacketRules
{
    public const int MinMoney = 32;
    public const int MaxMoney = 10240;
    public const int RockPaperScissorsMinMoney = 256;
    public const int MinCount = 1;
    public const int MaxCount = 100;
    public const int HeartbeatMinCount = 5;
    public const int GestureRock = 0;
    public const int GestureScissors = 1;
    public const int GesturePaper = 2;
    public const int MaxMessageUtf16Length = 20;
    public const string DefaultMessage = "恭喜发财，大吉大利";

    public const string TypeRandom = "random";
    public const string TypeAverage = "average";
    public const string TypeSpecify = "specify";
    public const string TypeHeartbeat = "heartbeat";
    public const string TypeRockPaperScissors = "rockPaperScissors";

    public static bool IsOrdinaryType(string? type) =>
        type is TypeRandom or TypeAverage or TypeSpecify;

    public static bool RequiresRiskAcceptance(string? type) =>
        string.Equals(type, TypeHeartbeat, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(type, TypeRockPaperScissors, StringComparison.OrdinalIgnoreCase);

    public static string DisplayName(string? type)
    {
        if (string.Equals(type, TypeRandom, StringComparison.OrdinalIgnoreCase))
        {
            return "拼手气红包";
        }

        if (string.Equals(type, TypeAverage, StringComparison.OrdinalIgnoreCase))
        {
            return "普通红包";
        }

        if (string.Equals(type, TypeSpecify, StringComparison.OrdinalIgnoreCase))
        {
            return "专属红包";
        }

        if (string.Equals(type, TypeHeartbeat, StringComparison.OrdinalIgnoreCase))
        {
            return "心跳红包";
        }

        if (string.Equals(type, TypeRockPaperScissors, StringComparison.OrdinalIgnoreCase))
        {
            return "猜拳红包";
        }

        if (string.Equals(type, "dice", StringComparison.OrdinalIgnoreCase))
        {
            return "骰子红包";
        }

        return "红包";
    }

    public static string CardFooterHint(string? type, int got, int count, bool claimedBySelf)
    {
        if (claimedBySelf)
        {
            return "已领取";
        }

        if (count > 0 && got >= count)
        {
            return "已被领完";
        }

        return DisplayName(type);
    }

    public static int ResolvePacketCount(string type, int count, int recipientCount) =>
        type == TypeSpecify ? recipientCount : count;

    public static int EstimatePrincipal(string type, int money, int count, int recipientCount)
    {
        var packets = ResolvePacketCount(type, count, recipientCount);
        if (type is TypeAverage or TypeSpecify)
        {
            return money * Math.Max(packets, 0);
        }

        return money;
    }

    public static (int Principal, int Pool, int Tax) EstimateSettlement(
        string type,
        int money,
        int count,
        int recipientCount,
        bool taxWaived = false)
    {
        var principal = EstimatePrincipal(type, money, count, recipientCount);
        if (principal <= 0)
        {
            return (0, 0, 0);
        }

        if (taxWaived)
        {
            return (principal, principal, 0);
        }

        var rate = type == TypeSpecify ? 0.01m : type == TypeRockPaperScissors ? 0.15m : 0.03m;
        var pool = (int)Math.Floor(principal * (1 - rate));
        var tax = principal - pool;
        return (principal, pool, tax);
    }

    public static string SanitizeMessage(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(raw.Length);
        foreach (var ch in raw)
        {
            if (IsAllowedMessageChar(ch))
            {
                builder.Append(ch);
            }
        }

        var text = builder.ToString().Trim();
        if (text.Length > MaxMessageUtf16Length)
        {
            text = text[..MaxMessageUtf16Length];
        }

        return text;
    }

    public static bool IsValidGesture(int? gesture) =>
        gesture is GestureRock or GestureScissors or GesturePaper;

    public static string GestureName(int gesture) => gesture switch
    {
        GestureRock => "石头",
        GestureScissors => "剪刀",
        GesturePaper => "布",
        _ => "出拳",
    };

    public static string GestureShortName(int? gesture) =>
        gesture is int value && IsValidGesture(value) ? GestureName(value) : "未出拳";

    public static string OutcomeName(string? outcome)
    {
        if (string.Equals(outcome, "win", StringComparison.OrdinalIgnoreCase))
        {
            return "获胜";
        }

        if (string.Equals(outcome, "lose", StringComparison.OrdinalIgnoreCase))
        {
            return "落败";
        }

        if (string.Equals(outcome, "tie", StringComparison.OrdinalIgnoreCase))
        {
            return "平局";
        }

        return string.Empty;
    }

    public static string OutcomeHeadline(string? outcome, bool viewerIsSender, bool viewerClaimed = true)
    {
        if (string.Equals(outcome, "tie", StringComparison.OrdinalIgnoreCase))
        {
            return "平局";
        }

        var claimerWon = string.Equals(outcome, "win", StringComparison.OrdinalIgnoreCase);
        if (viewerIsSender)
        {
            return claimerWon ? "对方获胜" : "你守住了";
        }

        if (viewerClaimed)
        {
            return claimerWon ? "你赢了" : "你输了";
        }

        return claimerWon ? "领取者获胜" : "领取者落败";
    }

    public static int SignedClaimerAmount(int amount, string? outcome)
    {
        if (string.Equals(outcome, "lose", StringComparison.OrdinalIgnoreCase))
        {
            return -Math.Abs(amount);
        }

        if (string.Equals(outcome, "win", StringComparison.OrdinalIgnoreCase))
        {
            return Math.Abs(amount);
        }

        if (string.Equals(outcome, "tie", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        return amount;
    }

    public static string? ValidateCreate(
        string type,
        int money,
        int count,
        IReadOnlyList<string>? recipientIds,
        string? message,
        bool riskAccepted,
        int? gesture = null)
    {
        if (type is not (TypeRandom or TypeAverage or TypeSpecify or TypeHeartbeat or TypeRockPaperScissors))
        {
            return "暂不支持该红包类型。";
        }

        var minMoney = type == TypeRockPaperScissors ? RockPaperScissorsMinMoney : MinMoney;
        if (money < minMoney || money > MaxMoney)
        {
            return $"金额须在 {minMoney} 到 {MaxMoney} 积分之间。";
        }

        if (type is TypeRandom or TypeAverage)
        {
            if (count < MinCount || count > MaxCount)
            {
                return $"份数须在 {MinCount} 到 {MaxCount} 之间。";
            }
        }
        else if (type == TypeHeartbeat)
        {
            if (count < HeartbeatMinCount || count > MaxCount)
            {
                return $"心跳红包份数须在 {HeartbeatMinCount} 到 {MaxCount} 之间。";
            }

            if (!riskAccepted)
            {
                return "发送心跳红包前须确认可能扣除积分的风险。";
            }
        }
        else if (type == TypeRockPaperScissors)
        {
            if (count != 1)
            {
                return "猜拳红包固定为 1 份。";
            }

            if (!IsValidGesture(gesture))
            {
                return "发送猜拳红包前须先出拳。";
            }

            if (!riskAccepted)
            {
                return "发送猜拳红包前须确认可能扣除积分的风险。";
            }
        }
        else
        {
            var ids = recipientIds ?? Array.Empty<string>();
            if (ids.Count != 1)
            {
                return "专属红包一次只能发给一个人。";
            }

            if (ids.Distinct(StringComparer.Ordinal).Count() != ids.Count)
            {
                return "专属红包接收人不能重复。";
            }
        }

        var sanitized = SanitizeMessage(message);
        if (!string.IsNullOrEmpty(message) && sanitized.Length == 0)
        {
            return "留言含有不支持的字符。";
        }

        if ((message ?? string.Empty).Length > MaxMessageUtf16Length)
        {
            return "留言最多 20 个字符。";
        }

        return null;
    }

    public static int? ResolveRockPaperScissorsStake(int? poolPoints, int? money)
    {
        if (poolPoints is > 0)
        {
            return poolPoints;
        }

        return money is > 0 ? money : null;
    }

    public static string FormatRockPaperScissorsStake(int? poolPoints, int? money)
    {
        var stake = ResolveRockPaperScissorsStake(poolPoints, money);
        return stake is int amount ? $"本局 {amount} 积分" : string.Empty;
    }

    public static string FormatPoints(int amount) =>
        amount.ToString("N0", CultureInfo.GetCultureInfo("zh-CN"));

    private static bool IsAllowedMessageChar(char ch)
    {
        if (char.IsControl(ch))
        {
            return false;
        }

        if (char.IsAsciiLetterOrDigit(ch) || char.IsWhiteSpace(ch))
        {
            return true;
        }

        if (ch is >= '\u4e00' and <= '\u9fff')
        {
            return true;
        }

        return ch is ',' or '，' or '.' or '。' or '！' or '!' or '?' or '？' or '《' or '》';
    }
}
