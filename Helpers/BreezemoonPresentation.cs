using System.Net;
using System.Text.RegularExpressions;
using FishPi.Desktop.Models.Breezemoon;

namespace FishPi.Desktop.Helpers;

public static class BreezemoonPresentation
{
    private static readonly Regex HtmlTagRegex = new("<.*?>", RegexOptions.Compiled | RegexOptions.Singleline);

    public static string ToPlainText(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return string.Empty;
        }

        var text = HtmlTagRegex.Replace(content, string.Empty);
        text = WebUtility.HtmlDecode(text);
        return text.Replace("\r\n", "\n").Trim();
    }

    public static string BuildQuoteMarkdown(BreezemoonDto dto, string? baseUrl = null)
    {
        var id = dto.EffectiveId;
        var userName = dto.EffectiveUserName;
        var root = string.IsNullOrWhiteSpace(baseUrl) ? "https://fishpi.cn" : baseUrl.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(id))
        {
            return string.Empty;
        }

        var url = string.IsNullOrWhiteSpace(userName)
            ? $"{root}/breezemoon/{Uri.EscapeDataString(id)}"
            : $"{root}/member/{Uri.EscapeDataString(userName)}/breezemoons/{Uri.EscapeDataString(id)}";
        return $"[清风明月]({url})";
    }
}
