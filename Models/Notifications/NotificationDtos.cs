using System.Text.Json;
using System.Text.Json.Serialization;
using FishPi.Desktop.Helpers;

namespace FishPi.Desktop.Models.Notifications;

public sealed class NotificationListData
{
    [JsonPropertyName("list")]
    public List<NotificationItemDto>? List { get; init; }

    [JsonPropertyName("items")]
    public List<NotificationItemDto>? Items { get; init; }

    [JsonPropertyName("pagination")]
    public NotificationPaginationDto? Pagination { get; init; }

    public IReadOnlyList<NotificationItemDto> EffectiveList =>
        (IReadOnlyList<NotificationItemDto>)(List ?? Items ?? new List<NotificationItemDto>());
}

public sealed class NotificationPaginationDto
{
    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("size")]
    public int Size { get; init; }

    [JsonPropertyName("total")]
    public int Total { get; init; }
}

public sealed class NotificationItemDto
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("type")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Type { get; init; }

    [JsonPropertyName("category")]
    public string? Category { get; init; }

    [JsonPropertyName("descriptionHtml")]
    public string? DescriptionHtml { get; init; }

    [JsonPropertyName("contentAvailable")]
    public bool? ContentAvailable { get; init; }

    [JsonPropertyName("oId")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? OId { get; init; }

    [JsonPropertyName("summary")]
    public string? Summary { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("plainText")]
    public string? PlainText { get; init; }

    [JsonPropertyName("preview")]
    public string? Preview { get; init; }

    [JsonPropertyName("text")]
    public string? Text { get; init; }

    [JsonPropertyName("content")]
    public string? Content { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("body")]
    public string? Body { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("sharpUrl")]
    public string? SharpUrl { get; init; }

    [JsonPropertyName("url")]
    public string? Url { get; init; }

    [JsonPropertyName("sentAt")]
    public string? SentAt { get; init; }

    [JsonPropertyName("createdAt")]
    [JsonConverter(typeof(FlexibleUnixMsJsonConverter))]
    public long CreatedAt { get; init; }

    [JsonPropertyName("createTime")]
    public string? CreateTime { get; init; }

    [JsonPropertyName("hasRead")]
    public bool? HasRead { get; init; }

    [JsonPropertyName("actor")]
    public NotificationActorDto? Actor { get; init; }

    [JsonPropertyName("author")]
    public NotificationActorDto? Author { get; init; }

    /// <summary>旧版「评论了你的文章」通知里的评论者昵称。</summary>
    [JsonPropertyName("commentAuthorName")]
    public string? CommentAuthorName { get; init; }

    [JsonPropertyName("commenter")]
    public NotificationActorDto? Commenter { get; init; }

    [JsonPropertyName("userNickname")]
    public string? UserNickname { get; init; }

    [JsonPropertyName("userName")]
    public string? UserName { get; init; }

    /// <summary>旧版回帖通知里常表示<strong>文章作者</strong>，勿当作评论者。</summary>
    [JsonPropertyName("authorName")]
    public string? AuthorName { get; init; }

    [JsonPropertyName("articleTitle")]
    public string? ArticleTitle { get; init; }

    [JsonPropertyName("dataId")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? DataId { get; init; }

    [JsonPropertyName("target")]
    public NotificationTargetDto? Target { get; init; }

    [JsonPropertyName("article")]
    public NotificationArticleRefDto? Article { get; init; }

    /// <summary>回帖通知正文：评论者 <see cref="NotificationCommentDto.Author"/>，正文 <see cref="NotificationCommentDto.Content"/>。</summary>
    [JsonPropertyName("comment")]
    public NotificationCommentDto? Comment { get; init; }

    [JsonPropertyName("commentContent")]
    public string? CommentContent { get; init; }

    [JsonPropertyName("commentArticleTitle")]
    public string? CommentArticleTitle { get; init; }

    [JsonPropertyName("commentArticleAuthorName")]
    public string? CommentArticleAuthorName { get; init; }

    [JsonPropertyName("commentCreateTime")]
    public string? CommentCreateTime { get; init; }

    [JsonPropertyName("targetTitle")]
    public string? TargetTitle { get; init; }

    [JsonPropertyName("dataType")]
    public int DataType { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; init; }

    [JsonIgnore]
    public string? ResolvedCommenterDisplay { get; set; }

    [JsonIgnore]
    public string? ResolvedCommenterLogin { get; set; }

    public string EffectiveId =>
        !string.IsNullOrWhiteSpace(Id) ? Id!.Trim()
        : string.IsNullOrWhiteSpace(OId) ? string.Empty : OId.Trim();

    public string ResolvePrimaryText() => NotificationText.ResolveBody(this);

    public string ResolveCommenterLabel() => NotificationText.ResolveCommenterLabel(this);

    public string? ResolveCommenterLogin() => NotificationText.ResolveCommenterLogin(this);

    public string? ResolveArticleTitle() => NotificationText.ResolveArticleTitle(this);

    public string? ResolveArticleAuthorLabel() => NotificationText.ResolveArticleAuthorLabel(this);

    public string ResolveCommentBody() => NotificationText.ResolveCommentBody(this);

    public string ResolveSystemActorLabel() => NotificationText.ResolveSystemActorLabel(this);

    public string? ResolveSystemActorLogin() => NotificationText.ResolveSystemActorLogin(this);

    public string ResolveSystemBody() => NotificationText.ResolveSystemBody(this);

    public DateTimeOffset? ResolveCreatedAt() => NotificationText.ResolveCreatedAt(this);

    /// <summary>通用通知仍可用；回帖请用 <see cref="ResolveCommenterLabel"/>。</summary>
    public string ResolveActorLabel() => ResolveCommenterLabel();
}

public sealed class NotificationTargetDto
{
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("articleTitle")]
    public string? ArticleTitle { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }
}

public sealed class NotificationArticleRefDto
{
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("preview")]
    public string? Preview { get; init; }

    [JsonPropertyName("authorName")]
    public string? AuthorName { get; init; }

    [JsonPropertyName("author")]
    public NotificationActorDto? Author { get; init; }
}

public sealed class NotificationCommentDto
{
    [JsonPropertyName("createdAt")]
    [JsonConverter(typeof(FlexibleUnixMsJsonConverter))]
    public long CreatedAt { get; init; }

    [JsonPropertyName("content")]
    public string? Content { get; init; }

    [JsonPropertyName("contentHtml")]
    public string? ContentHtml { get; init; }

    [JsonPropertyName("author")]
    public NotificationActorDto? Author { get; init; }

    [JsonPropertyName("articleId")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? ArticleId { get; init; }
}

public sealed class NotificationActorDto
{
    [JsonPropertyName("userNickname")]
    public string? UserNickname { get; init; }

    [JsonPropertyName("userName")]
    public string? UserName { get; init; }

    [JsonPropertyName("nickname")]
    public string? Nickname { get; init; }

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }
}

public sealed class NotificationMarkReadRequest
{
    [JsonPropertyName("type")]
    public string? Type { get; init; }
}

public sealed class NotificationMarkReadData
{
    [JsonPropertyName("changed")]
    public int Changed { get; init; }
}

public sealed class NotificationUnreadCountData
{
    [JsonPropertyName("count")]
    public int Count { get; init; }

    [JsonPropertyName("unreadCount")]
    public int UnreadCount { get; init; }

    [JsonPropertyName("commented")]
    public int Commented { get; init; }

    [JsonPropertyName("reply")]
    public int Reply { get; init; }

    [JsonPropertyName("at")]
    public int At { get; init; }

    [JsonPropertyName("following")]
    public int Following { get; init; }

    [JsonPropertyName("point")]
    public int Point { get; init; }

    [JsonPropertyName("broadcast")]
    public int Broadcast { get; init; }

    [JsonPropertyName("sysAnnounce")]
    public int SysAnnounce { get; init; }

    [JsonPropertyName("sys_announce")]
    public int SysAnnounceAlt { get; init; }

    [JsonPropertyName("newFollower")]
    public int NewFollower { get; init; }

    [JsonPropertyName("new_follower")]
    public int NewFollowerAlt { get; init; }

    [JsonPropertyName("unreadCommentedNotificationCnt")]
    public int LegacyCommented { get; init; }

    [JsonPropertyName("unreadReplyNotificationCnt")]
    public int LegacyReply { get; init; }

    [JsonPropertyName("unreadAtNotificationCnt")]
    public int LegacyAt { get; init; }

    [JsonPropertyName("unreadFollowingNotificationCnt")]
    public int LegacyFollowing { get; init; }

    [JsonPropertyName("unreadPointNotificationCnt")]
    public int LegacyPoint { get; init; }

    [JsonPropertyName("unreadBroadcastNotificationCnt")]
    public int LegacyBroadcast { get; init; }

    [JsonPropertyName("unreadSysAnnounceNotificationCnt")]
    public int LegacySysAnnounce { get; init; }

    [JsonPropertyName("unreadNewFollowerNotificationCnt")]
    public int LegacyNewFollower { get; init; }

    public int ResolveForApiType(string apiType) =>
        apiType.ToLowerInvariant() switch
        {
            "commented" => Pick(Commented, LegacyCommented),
            "reply" => Pick(Reply, LegacyReply),
            "at" => Pick(At, LegacyAt),
            "following" => Pick(Following, LegacyFollowing),
            "point" => Pick(Point, LegacyPoint),
            "broadcast" => Pick(Broadcast, LegacyBroadcast),
            "sys-announce" => Pick(SysAnnounce, SysAnnounceAlt, LegacySysAnnounce),
            "new_follower" => Pick(NewFollower, NewFollowerAlt, LegacyNewFollower),
            _ => UnreadCount > 0 ? UnreadCount : Count,
        };

    private static int Pick(params int[] values)
    {
        foreach (var v in values)
        {
            if (v > 0)
            {
                return v;
            }
        }

        return 0;
    }
}