using System.Text.Json.Serialization;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.Models.Breezemoon;

public sealed class BreezemoonListData
{
    [JsonPropertyName("list")]
    public List<BreezemoonDto>? List { get; init; }

    [JsonPropertyName("breezemoons")]
    public List<BreezemoonDto>? Breezemoons { get; init; }

    [JsonPropertyName("items")]
    public List<BreezemoonDto>? Items { get; init; }

    [JsonPropertyName("pagination")]
    public BreezemoonPaginationDto? Pagination { get; init; }

    [JsonPropertyName("hasMore")]
    public bool? HasMore { get; init; }

    public IReadOnlyList<BreezemoonDto> EffectiveList =>
        (IReadOnlyList<BreezemoonDto>)(List ?? Breezemoons ?? Items ?? new List<BreezemoonDto>());
}

public sealed class BreezemoonPaginationDto
{
    [JsonPropertyName("p")]
    public int Page { get; init; }

    [JsonPropertyName("size")]
    public int Size { get; init; }

    [JsonPropertyName("total")]
    public int Total { get; init; }

    [JsonPropertyName("pageCount")]
    public int PageCount { get; init; }

    [JsonPropertyName("paginationPageCount")]
    public int PaginationPageCount { get; init; }

    public int EffectivePageCount => PageCount > 0 ? PageCount : PaginationPageCount;
}

public sealed class BreezemoonDto
{
    [JsonPropertyName("oId")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? OId { get; init; }

    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("breezemoonAuthorName")]
    public string? AuthorName { get; init; }

    [JsonPropertyName("userName")]
    public string? UserName { get; init; }

    [JsonPropertyName("userNickname")]
    public string? UserNickname { get; init; }

    [JsonPropertyName("breezemoonAuthorNickname")]
    public string? AuthorNickname { get; init; }

    [JsonPropertyName("nickname")]
    public string? Nickname { get; init; }

    [JsonPropertyName("breezemoonContent")]
    public string? Content { get; init; }

    [JsonPropertyName("content")]
    public string? ContentAlt { get; init; }

    [JsonPropertyName("contentHtml")]
    public string? ContentHtml { get; init; }

    [JsonPropertyName("breezemoonContentRaw")]
    public string? ContentRaw { get; init; }

    [JsonPropertyName("timeAgo")]
    public string? TimeAgo { get; init; }

    [JsonPropertyName("breezemoonCreated")]
    public string? Created { get; init; }

    [JsonPropertyName("breezemoonCreateTime")]
    public string? CreateTime { get; init; }

    [JsonPropertyName("createdAt")]
    [JsonConverter(typeof(FlexibleUnixMsJsonConverter))]
    public long CreatedAt { get; init; }

    [JsonPropertyName("breezemoonCity")]
    public string? City { get; init; }

    [JsonPropertyName("author")]
    public ChatUserBriefDto? Author { get; init; }

    public string EffectiveId =>
        FirstNonEmpty(OId, Id) ?? string.Empty;

    public string EffectiveUserName =>
        FirstNonEmpty(AuthorName, UserName, Author?.UserName) ?? string.Empty;

    public string? EffectiveNickname =>
        FirstNonEmpty(UserNickname, AuthorNickname, Nickname, Author?.EffectiveNickname);

    public string EffectiveContent =>
        FirstNonEmpty(ContentRaw, ContentAlt, Content, ContentHtml) ?? string.Empty;

    public string EffectiveTimeText =>
        FirstNonEmpty(TimeAgo, Created, CreateTime, FormatCreatedAt(CreatedAt)) ?? string.Empty;

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }

    private static string? FormatCreatedAt(long createdAt)
    {
        if (createdAt <= 0)
        {
            return null;
        }

        var ms = createdAt < 10_000_000_000 ? createdAt * 1000 : createdAt;
        return DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().ToString("MM-dd HH:mm");
    }
}

public sealed class BreezemoonListResult
{
    public bool Success { get; init; }

    public IReadOnlyList<BreezemoonDto> Items { get; init; } = Array.Empty<BreezemoonDto>();

    public int Page { get; init; }

    public int PageCount { get; init; }

    public bool HasMore { get; init; }

    public string? ErrorMessage { get; init; }

    public static BreezemoonListResult Ok(
        IReadOnlyList<BreezemoonDto> items,
        int page,
        int pageCount,
        bool hasMore) =>
        new()
        {
            Success = true,
            Items = items,
            Page = page,
            PageCount = pageCount,
            HasMore = hasMore,
        };

    public static BreezemoonListResult Fail(string message) =>
        new() { ErrorMessage = message };
}

public sealed class BreezemoonPublishResult
{
    public bool Success { get; init; }

    public string? ErrorMessage { get; init; }

    public static BreezemoonPublishResult Ok() => new() { Success = true };

    public static BreezemoonPublishResult Fail(string message) =>
        new() { ErrorMessage = message };
}
