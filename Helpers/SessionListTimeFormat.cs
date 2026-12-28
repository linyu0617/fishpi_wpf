using System.Globalization;

namespace FishPi.Desktop.Helpers;

public static class SessionListTimeFormat
{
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
}