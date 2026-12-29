namespace FishPi.Desktop.Models.Emotion;

public sealed class EmojiPage<T>
{
    public required IReadOnlyList<T> List { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int Total { get; init; }

    public int PageCount { get; init; }

    public bool HasMore => Page < PageCount;
}