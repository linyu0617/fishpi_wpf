using System.Text.Json;
using FishPi.Desktop.Models.Notifications;

namespace FishPi.Desktop.Helpers;

/// <summary>兼容 v3 / 旧版未读计数 JSON（扁平字段、嵌套 counts、带连字符的 type 名）。</summary>
internal static class NotificationUnreadCountParser
{
    public static NotificationUnreadCountData? TryParse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            return TryParse(doc.RootElement);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static NotificationUnreadCountData? TryParse(JsonElement root)
    {
        var data = UnwrapData(root);
        if (data.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        CollectCounts(data, counts);

        foreach (var nestKey in new[] { "counts", "byType", "types", "unread", "channels" })
        {
            if (data.TryGetProperty(nestKey, out var nested) && nested.ValueKind == JsonValueKind.Object)
            {
                CollectCounts(nested, counts);
            }
        }

        return new NotificationUnreadCountData
        {
            Count = Read(counts, "count", "unreadNotificationCnt", "unreadCount"),
            UnreadCount = Read(counts, "unreadCount", "unreadNotificationCnt", "count"),
            Commented = Read(counts, "commented", "unreadCommentedNotificationCnt"),
            Reply = Read(counts, "reply", "unreadReplyNotificationCnt"),
            At = Read(counts, "at", "unreadAtNotificationCnt"),
            Following = Read(counts, "following", "unreadFollowingNotificationCnt"),
            Point = Read(counts, "point", "unreadPointNotificationCnt"),
            Broadcast = Read(counts, "broadcast", "unreadBroadcastNotificationCnt"),
            SysAnnounce = Read(counts, "sysAnnounce", "sys_announce", "sys-announce", "unreadSysAnnounceNotificationCnt"),
            SysAnnounceAlt = Read(counts, "sys_announce", "sys-announce"),
            NewFollower = Read(counts, "newFollower", "new_follower", "unreadNewFollowerNotificationCnt"),
            NewFollowerAlt = Read(counts, "new_follower"),
            LegacyCommented = Read(counts, "unreadCommentedNotificationCnt"),
            LegacyReply = Read(counts, "unreadReplyNotificationCnt"),
            LegacyAt = Read(counts, "unreadAtNotificationCnt"),
            LegacyFollowing = Read(counts, "unreadFollowingNotificationCnt"),
            LegacyPoint = Read(counts, "unreadPointNotificationCnt"),
            LegacyBroadcast = Read(counts, "unreadBroadcastNotificationCnt"),
            LegacySysAnnounce = Read(counts, "unreadSysAnnounceNotificationCnt"),
            LegacyNewFollower = Read(counts, "unreadNewFollowerNotificationCnt"),
        };
    }

    private static JsonElement UnwrapData(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out var data))
        {
            return data;
        }

        return root;
    }

    private static void CollectCounts(JsonElement obj, Dictionary<string, int> counts)
    {
        foreach (var prop in obj.EnumerateObject())
        {
            if (TryReadInt(prop.Value, out var n))
            {
                counts[prop.Name] = n;
                continue;
            }

            if (prop.Value.ValueKind == JsonValueKind.Object
                && (prop.Value.TryGetProperty("count", out var c) || prop.Value.TryGetProperty("unreadCount", out c)
                    || prop.Value.TryGetProperty("unread", out c))
                && TryReadInt(c, out n))
            {
                counts[prop.Name] = n;
            }
        }
    }

    private static int Read(Dictionary<string, int> counts, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (counts.TryGetValue(key, out var n) && n > 0)
            {
                return n;
            }
        }

        foreach (var key in keys)
        {
            if (counts.TryGetValue(key, out var n))
            {
                return n;
            }
        }

        return 0;
    }

    private static bool TryReadInt(JsonElement el, out int value)
    {
        value = 0;
        switch (el.ValueKind)
        {
            case JsonValueKind.Number:
                return el.TryGetInt32(out value);
            case JsonValueKind.String:
                return int.TryParse(el.GetString(), out value);
            default:
                return false;
        }
    }
}