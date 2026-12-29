namespace FishPi.Desktop.Helpers;

/// <summary>按用户标识生成稳定的默认头像底色（功能模块通知等）。</summary>
public static class UserAvatarPalette
{
    private static readonly string[] Backgrounds =
    [
        "#FF1677FF",
        "#FF5B5BF0",
        "#FF00B578",
        "#FFFF8C42",
        "#FFFFB020",
        "#FF52C41A",
        "#FF4A5D7A",
        "#FFFF6B9D",
        "#FF023F7E",
        "#FF13A8A8",
    ];

    public static string GetBackground(string? seed)
    {
        if (string.IsNullOrWhiteSpace(seed))
        {
            return ChatUiConstants.ChatAvatarBackground;
        }

        var hash = 0;
        foreach (var ch in seed.Trim())
        {
            hash = (hash * 31) + ch;
        }

        if (hash < 0)
        {
            hash = -hash;
        }

        return Backgrounds[hash % Backgrounds.Length];
    }
}