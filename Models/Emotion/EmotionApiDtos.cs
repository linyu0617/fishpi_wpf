using System.Text.Json.Serialization;

namespace FishPi.Desktop.Models.Emotion;

public sealed class EmotionOptionsData
{
    [JsonPropertyName("groups")]
    public List<List<string>>? Groups { get; init; }

    [JsonPropertyName("defaults")]
    public List<string>? Defaults { get; init; }

    [JsonPropertyName("groupNames")]
    public List<string>? GroupNames { get; init; }
}

public sealed class EmotionOptionsResult
{
    public required IReadOnlyList<IReadOnlyList<string>> Groups { get; init; }

    public required IReadOnlyList<string> Defaults { get; init; }

    public IReadOnlyList<string>? GroupNames { get; init; }
}

public sealed class FrequentEmotionsData
{
    [JsonPropertyName("emotions")]
    public List<string>? Emotions { get; init; }
}

public sealed class EmojiPaginationDto
{
    [JsonPropertyName("p")]
    public int P { get; init; }

    [JsonPropertyName("size")]
    public int Size { get; init; }

    [JsonPropertyName("total")]
    public int Total { get; init; }

    [JsonPropertyName("pageCount")]
    public int PageCount { get; init; }
}

public sealed class EmojiGroupDto
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("type")]
    public int Type { get; init; }

    [JsonPropertyName("sort")]
    public int Sort { get; init; }
}

public sealed class EmojiItemDto
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("emojiId")]
    public string? EmojiId { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("sort")]
    public int Sort { get; init; }

    [JsonPropertyName("url")]
    public string? Url { get; init; }
}

public sealed class EmojiGroupListData
{
    [JsonPropertyName("list")]
    public List<EmojiGroupDto>? List { get; init; }

    [JsonPropertyName("pagination")]
    public EmojiPaginationDto? Pagination { get; init; }
}

public sealed class EmojiItemListData
{
    [JsonPropertyName("list")]
    public List<EmojiItemDto>? List { get; init; }

    [JsonPropertyName("pagination")]
    public EmojiPaginationDto? Pagination { get; init; }
}