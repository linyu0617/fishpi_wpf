namespace FishPi.Desktop.Helpers;

public static class DmSessionKeys
{
    public const string Prefix = "fishpi:dm:";

    public static string ForPeer(string peerId) => Prefix + peerId.Trim();

    public static bool TryParsePeerId(string sessionKey, out string peerId)
    {
        peerId = string.Empty;
        if (string.IsNullOrWhiteSpace(sessionKey) ||
            !sessionKey.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        peerId = sessionKey[Prefix.Length..].Trim();
        return peerId.Length > 0;
    }
}