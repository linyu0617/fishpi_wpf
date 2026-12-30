namespace FishPi.Desktop.Helpers;

/// <summary>需要任务栏提醒的会话（不含大厅聊天室）。</summary>
public static class DesktopAttentionPolicy
{
    public static readonly string SystemNotificationApiType = "sys-announce";

    public static bool IsDmSessionKey(string sessionKey) =>
        DmSessionKeys.TryParsePeerId(sessionKey, out _);

    public static bool IsSystemNotificationSessionKey(string sessionKey) =>
        NotificationSessionKeys.TryParseChannelKind(sessionKey, out var kind)
        && string.Equals(kind, "system", StringComparison.Ordinal);

    public static bool ShouldFlashForDmUnread(int previousTotal, int currentTotal) =>
        currentTotal > previousTotal;

    public static bool ShouldFlashForSystemUnread(int previous, int current) =>
        current > previous;

    /// <summary>窗口未激活或已最小化时，才需要任务栏闪烁。</summary>
    public static bool ShouldFlashTaskbar(bool isWindowActive, bool isMinimized) =>
        isMinimized || !isWindowActive;
}