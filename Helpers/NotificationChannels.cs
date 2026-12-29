namespace FishPi.Desktop.Helpers;

/// <summary>站内通知频道（与 v3 <c>GET /me/notifications?type=</c> 对齐）。</summary>
public sealed class NotificationChannelDefinition
{
    public required string Kind { get; init; }

    public required string ApiType { get; init; }

    public required string Title { get; init; }

    /// <summary>Segoe MDL2 Assets 字形。</summary>
    public required string IconGlyph { get; init; }

    public required string AvatarBackground { get; init; }

    public string AvatarForeground { get; init; } = "White";

    /// <summary>除 <see cref="ApiType"/> 外需要合并拉取的类型（如「其他」）。</summary>
    public IReadOnlyList<string> SupplementalApiTypes { get; init; } = Array.Empty<string>();

    public static IReadOnlyList<NotificationChannelDefinition> All { get; } =
    [
        new()
        {
            Kind = "commented",
            ApiType = "commented",
            Title = "回帖",
            IconGlyph = "\uE8BD",
            AvatarBackground = "#FF1677FF",
        },
        new()
        {
            Kind = "reply",
            ApiType = "reply",
            Title = "回复",
            IconGlyph = "\uE97A",
            AvatarBackground = "#FF5B5BF0",
        },
        new()
        {
            Kind = "at",
            ApiType = "at",
            Title = "@我",
            IconGlyph = "\uE756",
            AvatarBackground = "#FFFF8C42",
        },
        new()
        {
            Kind = "following",
            ApiType = "following",
            Title = "关注",
            IconGlyph = "\uE716",
            AvatarBackground = "#FF00B578",
        },
        new()
        {
            Kind = "point",
            ApiType = "point",
            Title = "积分",
            IconGlyph = "\uE8CB",
            AvatarBackground = "#FFFFB020",
        },
        new()
        {
            Kind = "broadcast",
            ApiType = "broadcast",
            Title = "同城",
            IconGlyph = "\uE707",
            AvatarBackground = "#FF52C41A",
        },
        new()
        {
            Kind = "system",
            ApiType = "sys-announce",
            Title = "系统",
            IconGlyph = "\uE7E7",
            AvatarBackground = "#FF4A5D7A",
        },
        new()
        {
            Kind = "other",
            ApiType = "new_follower",
            Title = "其他",
            IconGlyph = "\uE71B",
            AvatarBackground = "#FFFF6B9D",
            SupplementalApiTypes = new[] { "other" },
        },
    ];

    public static NotificationChannelDefinition? TryGet(string kind) =>
        All.FirstOrDefault(c => string.Equals(c.Kind, kind, StringComparison.Ordinal));

    public static NotificationChannelDefinition? TryGetByApiType(string apiType) =>
        All.FirstOrDefault(c => string.Equals(c.ApiType, apiType, StringComparison.OrdinalIgnoreCase));
}