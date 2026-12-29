namespace FishPi.Desktop.Helpers;

/// <summary>
/// 主界面右侧「聊天表面」所属业务模块。UI 可共用气泡与消息列表，但数据与交互必须按模块分流。
/// </summary>
public enum SessionModule
{
    /// <summary>侧栏占位或未接入的会话（工作、免打扰等）。</summary>
    Unknown,

    /// <summary>聊天模块：大厅、私信。可发送、轮询聊天消息、@、截图等。</summary>
    Chat,

    /// <summary>功能模块：通知频道等只读表面。走通知 API，无输入框，展示逻辑独立。</summary>
    Feature,
}

public static class SessionModuleResolver
{
    public const string HallSessionKey = "fishpi:hall";

    public static SessionModule Resolve(string? sessionKey)
    {
        if (string.IsNullOrWhiteSpace(sessionKey))
        {
            return SessionModule.Unknown;
        }

        if (NotificationSessionKeys.TryParseChannelKind(sessionKey, out _))
        {
            return SessionModule.Feature;
        }

        if (string.Equals(sessionKey, HallSessionKey, StringComparison.Ordinal) ||
            DmSessionKeys.TryParsePeerId(sessionKey, out _))
        {
            return SessionModule.Chat;
        }

        return SessionModule.Unknown;
    }

    public static bool IsHall(string? sessionKey) =>
        string.Equals(sessionKey, HallSessionKey, StringComparison.Ordinal);
}