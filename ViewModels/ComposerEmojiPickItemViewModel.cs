namespace FishPi.Desktop.ViewModels;

public sealed class ComposerEmojiPickItemViewModel
{
    public ComposerEmojiPickItemViewModel(
        string displayName,
        string insertMarkdown,
        string? previewText,
        string? imageUrl,
        bool isImage)
    {
        DisplayName = displayName;
        InsertMarkdown = insertMarkdown;
        PreviewText = previewText;
        ImageUrl = imageUrl;
        IsImage = isImage;
    }

    public string DisplayName { get; }

    public string InsertMarkdown { get; }

    public string? PreviewText { get; }

    public string? ImageUrl { get; }

    public bool IsImage { get; }

    public string CellText => PreviewText ?? DisplayName;

    public double CellFontSize => IsImage ? 11 : PreviewText is not null ? 20 : 11;

    public bool IsUnicodePreview => PreviewText is not null;
}