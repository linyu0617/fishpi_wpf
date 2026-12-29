namespace FishPi.Desktop.Helpers;

public static class NotificationSessionKeys
{
    public const string Prefix = "fishpi:notice:";

    public static string ForChannel(string channelKind) => Prefix + channelKind.Trim();

    public static bool TryParseChannelKind(string sessionKey, out string channelKind)
    {
        channelKind = string.Empty;
        if (string.IsNullOrWhiteSpace(sessionKey) ||
            !sessionKey.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        channelKind = sessionKey[Prefix.Length..].Trim();
        return channelKind.Length > 0;
    }
}