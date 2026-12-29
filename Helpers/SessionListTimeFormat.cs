using System.Globalization;

namespace FishPi.Desktop.Helpers;

public static class SessionListTimeFormat
{
    public static DateTimeOffset? FromApiSentAt(string? sentAt)
    {
        if (string.IsNullOrWhiteSpace(sentAt))
        {
            return null;
        }

        if (DateTimeOffset.TryParse(
                sentAt.Trim(),
                CultureInfo.CurrentCulture,
                DateTimeStyles.AssumeLocal,
                out var local))
        {
            return local;
        }

        if (DateTimeOffset.TryParse(
                sentAt.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out var universal))
        {
            return universal.ToLocalTime();
        }

        return null;
    }

    public static DateTimeOffset? FromApiCreatedAt(long createdAt)
    {
        if (createdAt <= 0)
        {
            return null;
        }

        try
        {
            return createdAt >= 1_000_000_000_000L
                ? DateTimeOffset.FromUnixTimeMilliseconds(createdAt).ToLocalTime()
                : DateTimeOffset.FromUnixTimeSeconds(createdAt).ToLocalTime();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>当天显示时间，此前显示日期。</summary>
    public static string FormatLastMessageTime(DateTimeOffset? timestamp)
    {
        if (timestamp is null)
        {
            return string.Empty;
        }

        var local = timestamp.Value.ToLocalTime();
        var today = DateTime.Now.Date;
        if (local.Date == today)
        {
            return local.ToString("HH:mm", CultureInfo.CurrentCulture);
        }

        return local.ToString("yyyy/M/d", CultureInfo.CurrentCulture);
    }

    /// <summary>通知气泡：当天显示时刻，近期显示日期+时刻。</summary>
    public static string FormatNotificationDetailTime(DateTimeOffset? timestamp)
    {
        if (timestamp is null)
        {
            return string.Empty;
        }

        var local = timestamp.Value.ToLocalTime();
        var today = DateTime.Now.Date;
        if (local.Date == today)
        {
            return local.ToString("今天 HH:mm", CultureInfo.CurrentCulture);
        }

        if (local.Date == today.AddDays(-1))
        {
            return local.ToString("'昨天' HH:mm", CultureInfo.CurrentCulture);
        }

        if (local.Year == today.Year)
        {
            return local.ToString("M月d日 HH:mm", CultureInfo.CurrentCulture);
        }

        return local.ToString("yyyy年M月d日 HH:mm", CultureInfo.CurrentCulture);
    }
}