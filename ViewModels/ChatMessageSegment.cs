namespace FishPi.Desktop.ViewModels;

public enum ChatMessageSegmentKind
{
    Plain,
    Mention,
    Link,
    BreezemoonLink,
    Image,
    Emoji,
}

public sealed class ChatMessageSegment
{
    public ChatMessageSegmentKind Kind { get; init; }

    public string Text { get; init; } = string.Empty;

    public string? NavigateUri { get; init; }
}