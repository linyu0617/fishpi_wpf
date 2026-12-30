using System.Windows.Media;

namespace FishPi.Desktop.Helpers;

/// <summary>按红包类型区分的卡片配色。</summary>
public sealed class RedPacketSkin
{
    private RedPacketSkin(
        string type,
        string glyph,
        Color card,
        Color cardDeep,
        Color accent,
        Color iconForeground,
        Color subtitle)
    {
        Type = type;
        Glyph = glyph;
        Card = card;
        CardDeep = cardDeep;
        Muted = GrayOut(card, 0.78);
        Accent = accent;
        IconForeground = iconForeground;
        Subtitle = subtitle;
        CardBrush = Freeze(card);
        CardDeepBrush = Freeze(cardDeep);
        MutedBrush = Freeze(Muted);
        AccentBrush = Freeze(accent);
        IconForegroundBrush = Freeze(iconForeground);
        SubtitleBrush = Freeze(subtitle);
        CardGradient = FreezeGradient(card, cardDeep);
        MutedGradient = FreezeGradient(Muted, Darken(GrayOut(cardDeep, 0.78), 0.06));
        MutedAccentBrush = Freeze(GrayOut(accent, 0.62));
        MutedIconForegroundBrush = Freeze(GrayOut(iconForeground, 0.55));
        MutedSubtitleBrush = Freeze(GrayOut(subtitle, 0.58));
        FooterBrush = Freeze(Color.FromArgb(0x55, 0x00, 0x00, 0x00));
        MutedFooterBrush = Freeze(Color.FromArgb(0x44, 0x00, 0x00, 0x00));
    }

    public string Type { get; }

    public string Glyph { get; }

    public Color Card { get; }

    public Color CardDeep { get; }

    public Color Muted { get; }

    public Color Accent { get; }

    public Color IconForeground { get; }

    public Color Subtitle { get; }

    public Brush CardBrush { get; }

    public Brush CardDeepBrush { get; }

    public Brush MutedBrush { get; }

    public Brush AccentBrush { get; }

    public Brush IconForegroundBrush { get; }

    public Brush SubtitleBrush { get; }

    public Brush CardGradient { get; }

    public Brush MutedGradient { get; }

    public Brush MutedAccentBrush { get; }

    public Brush MutedIconForegroundBrush { get; }

    public Brush MutedSubtitleBrush { get; }

    public Brush FooterBrush { get; }

    public Brush MutedFooterBrush { get; }

    public static RedPacketSkin For(string? type)
    {
        if (string.Equals(type, RedPacketRules.TypeAverage, StringComparison.OrdinalIgnoreCase))
        {
            return Average;
        }

        if (string.Equals(type, RedPacketRules.TypeSpecify, StringComparison.OrdinalIgnoreCase))
        {
            return Specify;
        }

        if (string.Equals(type, RedPacketRules.TypeHeartbeat, StringComparison.OrdinalIgnoreCase))
        {
            return Heartbeat;
        }

        if (string.Equals(type, RedPacketRules.TypeRockPaperScissors, StringComparison.OrdinalIgnoreCase))
        {
            return RockPaperScissors;
        }

        return Random;
    }

    public static RedPacketSkin Random { get; } = new(
        RedPacketRules.TypeRandom,
        "拼",
        Color.FromRgb(0xE2, 0x3B, 0x32),
        Color.FromRgb(0xC4, 0x2A, 0x24),
        Color.FromRgb(0xF8, 0xD5, 0x7A),
        Color.FromRgb(0xC4, 0x3A, 0x2A),
        Color.FromRgb(0xFF, 0xE2, 0xC4));

    public static RedPacketSkin Average { get; } = new(
        RedPacketRules.TypeAverage,
        "普",
        Color.FromRgb(0xF0, 0x8A, 0x2A),
        Color.FromRgb(0xD9, 0x72, 0x16),
        Color.FromRgb(0xFF, 0xE0, 0x8A),
        Color.FromRgb(0xC4, 0x6A, 0x12),
        Color.FromRgb(0xFF, 0xF0, 0xD2));

    public static RedPacketSkin Specify { get; } = new(
        RedPacketRules.TypeSpecify,
        "专",
        Color.FromRgb(0xE8, 0x5A, 0x8C),
        Color.FromRgb(0xD1, 0x43, 0x78),
        Color.FromRgb(0xFF, 0xD0, 0xE0),
        Color.FromRgb(0xC4, 0x3A, 0x6A),
        Color.FromRgb(0xFF, 0xE4, 0xEE));

    public static RedPacketSkin Heartbeat { get; } = new(
        RedPacketRules.TypeHeartbeat,
        "心",
        Color.FromRgb(0x8B, 0x5C, 0xF6),
        Color.FromRgb(0x73, 0x3E, 0xE0),
        Color.FromRgb(0xE4, 0xD4, 0xFF),
        Color.FromRgb(0x6D, 0x3A, 0xC9),
        Color.FromRgb(0xEE, 0xE4, 0xFF));

    public static RedPacketSkin RockPaperScissors { get; } = new(
        RedPacketRules.TypeRockPaperScissors,
        "拳",
        Color.FromRgb(0x3B, 0x82, 0xF6),
        Color.FromRgb(0x25, 0x63, 0xEB),
        Color.FromRgb(0xD6, 0xE6, 0xFF),
        Color.FromRgb(0x1D, 0x4E, 0xD8),
        Color.FromRgb(0xE0, 0xEC, 0xFF));

    private static SolidColorBrush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush FreezeGradient(Color top, Color bottom)
    {
        var brush = new LinearGradientBrush(top, bottom, 90);
        brush.Freeze();
        return brush;
    }

    private static Color Darken(Color color, double amount)
    {
        byte Scale(byte channel) => (byte)Math.Clamp(channel * (1 - amount), 0, 255);
        return Color.FromRgb(Scale(color.R), Scale(color.G), Scale(color.B));
    }

    private static Color GrayOut(Color color, double amount)
    {
        var gray = (byte)Math.Clamp(0.299 * color.R + 0.587 * color.G + 0.114 * color.B, 0, 255);
        byte Mix(byte channel) => (byte)Math.Clamp(channel + (gray - channel) * amount, 0, 255);
        return Color.FromRgb(Mix(color.R), Mix(color.G), Mix(color.B));
    }
}
