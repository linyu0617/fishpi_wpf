namespace FishPi.Desktop.Helpers;

public static class ChatImageMarkdown
{
    public static string Format(string alt, string httpsUrl)
    {
        var name = (alt ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
        if (string.IsNullOrWhiteSpace(name))
        {
            name = "image";
        }

        var destination = httpsUrl.Trim().Replace("<", "%3C").Replace(">", "%3E")
            .Replace("(", "\\(").Replace(")", "\\)");
        return $"![{name}]({destination})";
    }
}