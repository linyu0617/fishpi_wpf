using System.Text;

namespace FishPi.Desktop.Helpers;

/// <summary>
/// 将 Unicode 表情映射为 Twemoji 彩色 PNG，供 WPF 预览（系统字体在 TextBlock 中常为单色）。
/// </summary>
public static class ColoredEmojiPreview
{
    private const string TwemojiAssetPath = "/gh/jdecked/twemoji@15.1.0/assets/72x72/";

    /// <summary>优先走当前网络更稳的镜像，失败时由图片加载器再试其它 jsDelivr 节点。</summary>
    public static readonly string[] TwemojiCdnHosts =
    [
        "gcore.jsdelivr.net",
        "cdn.jsdelivr.net",
        "fastly.jsdelivr.net",
    ];

    public static bool IsEmojiGrapheme(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        var hasEmoji = false;
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.Value is 0x200D or 0xFE0F or 0xFE0E)
            {
                continue;
            }

            if (IsEmojiRune(rune))
            {
                if (rune.Value is not (0x200D or 0xFE0F or 0xFE0E))
                {
                    hasEmoji = true;
                }

                continue;
            }

            return false;
        }

        return hasEmoji;
    }

    private static bool IsEmojiRune(Rune rune)
    {
        var value = rune.Value;
        if (value is 0x200D or 0xFE0F or 0xFE0E or 0x20E3)
        {
            return true;
        }

        if (value is 0x00A9 or 0x00AE or 0x203C or 0x2049 or 0x2122 or 0x2139 or 0x2194 or 0x2195 or 0x3030 or 0x303D)
        {
            return true;
        }

        if (value >= 0x1F1E6 && value <= 0x1F1FF)
        {
            return true;
        }

        if (value >= 0x1F300 && value <= 0x1FAFF)
        {
            return true;
        }

        if (value >= 0x1F3FB && value <= 0x1F3FF)
        {
            return true;
        }

        if (value >= 0x2600 && value <= 0x27BF)
        {
            return true;
        }

        if (value >= 0x2300 && value <= 0x23FF)
        {
            return true;
        }

        if (value >= 0x2B05 && value <= 0x2B55)
        {
            return true;
        }

        return false;
    }

    public static string? TryGetTwemojiUrl(string emoji)
    {
        if (string.IsNullOrEmpty(emoji) || !IsEmojiGrapheme(emoji))
        {
            return null;
        }

        var parts = new List<string>();
        foreach (var rune in emoji.EnumerateRunes())
        {
            if (rune.Value is 0xFE0F or 0xFE0E)
            {
                continue;
            }

            parts.Add(rune.Value.ToString("x"));
        }

        if (parts.Count == 0)
        {
            return null;
        }

        return "https://" + TwemojiCdnHosts[0] + TwemojiAssetPath + string.Join('-', parts) + ".png";
    }

    public static IReadOnlyList<string> EnumerateJsDelivrMirrorUrls(string absoluteUrl)
    {
        if (!Uri.TryCreate(absoluteUrl, UriKind.Absolute, out var uri) ||
            uri.Host.IndexOf("jsdelivr.net", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return [absoluteUrl];
        }

        var urls = new List<string>(TwemojiCdnHosts.Length + 1);
        foreach (var host in TwemojiCdnHosts)
        {
            var builder = new UriBuilder(uri) { Host = host };
            var mirrored = builder.Uri.ToString();
            if (!urls.Contains(mirrored, StringComparer.OrdinalIgnoreCase))
            {
                urls.Add(mirrored);
            }
        }

        if (!urls.Contains(absoluteUrl, StringComparer.OrdinalIgnoreCase))
        {
            urls.Add(absoluteUrl);
        }

        return urls;
    }
}