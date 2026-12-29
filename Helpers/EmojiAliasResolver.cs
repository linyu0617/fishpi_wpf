namespace FishPi.Desktop.Helpers;

public static class EmojiAliasResolver
{
    public static bool TryResolve(string alias, out string? imageUrl, out string? unicodeGlyph)
    {
        imageUrl = null;
        unicodeGlyph = null;

        if (string.IsNullOrWhiteSpace(alias))
        {
            return false;
        }

        var key = alias.Trim();
        if (!VditorEmojiCatalog.TryGetPreview(key, out var text, out var vditorUrl))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(vditorUrl))
        {
            imageUrl = vditorUrl;
            return true;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        unicodeGlyph = text;
        imageUrl = ColoredEmojiPreview.TryGetTwemojiUrl(text);
        return imageUrl is not null || unicodeGlyph is not null;
    }
}