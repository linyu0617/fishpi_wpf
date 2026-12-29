using System.IO;
using System.Reflection;
using System.Text.Json;

namespace FishPi.Desktop.Helpers;

/// <summary>
/// Vditor/Lute 别名 → Unicode 或内置 PNG 预览，与官网 <c>labels</c> 映射一致。
/// </summary>
public static class VditorEmojiCatalog
{
    public const string CdnEmojiBase = "https://file.fishpi.cn/vditor/latest/dist/images/emoji/";

    private const string EmojiSiteToken = "${emojiSite}/";

    private static readonly Lazy<IReadOnlyDictionary<string, string>> AliasLabels = new(LoadAliases);

    public static bool TryGetPreview(string alias, out string? previewText, out string? previewImageUrl)
    {
        previewText = null;
        previewImageUrl = null;

        if (string.IsNullOrWhiteSpace(alias) || !AliasLabels.Value.TryGetValue(alias.Trim(), out var label))
        {
            return false;
        }

        if (label.StartsWith(EmojiSiteToken, StringComparison.Ordinal))
        {
            previewImageUrl = CdnEmojiBase + label[EmojiSiteToken.Length..];
            return true;
        }

        previewText = label;
        return true;
    }

    private static IReadOnlyDictionary<string, string> LoadAliases()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(static name => name.EndsWith("vditor-emoji-aliases.json", StringComparison.Ordinal));
        if (resourceName is null)
        {
            return new Dictionary<string, string>();
        }

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return new Dictionary<string, string>();
        }

        using var reader = new StreamReader(stream);
        var json = reader.ReadToEnd();
        var map = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
        return map ?? new Dictionary<string, string>();
    }
}