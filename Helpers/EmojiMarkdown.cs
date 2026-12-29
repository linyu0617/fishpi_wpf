namespace FishPi.Desktop.Helpers;

public static class EmojiMarkdown
{
    public static string FormatAlias(string name) => $":{name}:";

    public static string FormatImage(string name, string url)
    {
        var safeName = SanitizeAltText(name);
        var destination = url.Replace("<", "%3C", StringComparison.Ordinal)
            .Replace(">", "%3E", StringComparison.Ordinal);
        destination = System.Text.RegularExpressions.Regex.Replace(destination, @"[()]", "\\$&");
        return $"![{safeName}]({destination})";
    }

    public static string Format(string name, string? url, string? aliasText = null)
    {
        if (!string.IsNullOrWhiteSpace(url))
        {
            return FormatImage(name, url);
        }

        return string.IsNullOrWhiteSpace(aliasText) ? FormatAlias(name) : aliasText;
    }

    private static string SanitizeAltText(string name)
    {
        var sanitized = System.Text.RegularExpressions.Regex.Replace(name, @"[\u0000-\u001f\u007f]", " ");
        sanitized = sanitized.Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);
        return System.Text.RegularExpressions.Regex.Replace(sanitized, @"[\[\]\\]", "\\$&");
    }
}