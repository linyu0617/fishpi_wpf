namespace FishPi.Desktop.ViewModels;

public enum ComposerEmojiCategoryKind
{
    Frequent,
    Catalog,
    Image,
}

public sealed class ComposerEmojiCategoryViewModel
{
    public ComposerEmojiCategoryViewModel(string? categoryKey, string title, ComposerEmojiCategoryKind kind)
    {
        CategoryKey = categoryKey;
        Title = title;
        Kind = kind;
    }

    public string? CategoryKey { get; }

    public string Title { get; }

    public ComposerEmojiCategoryKind Kind { get; }
}