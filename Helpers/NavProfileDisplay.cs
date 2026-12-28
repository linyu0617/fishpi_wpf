using FishPi.Desktop.Services.Http;

namespace FishPi.Desktop.Helpers;

public static class NavProfileDisplay
{
    public static string GetAvatarInitial(string? displayUserName)
    {
        if (string.IsNullOrWhiteSpace(displayUserName))
        {
            return "摸鱼";
        }

        var trimmed = displayUserName.Trim();
        return trimmed.Length >= 2 ? trimmed[..2] : trimmed;
    }

    public static string ResolveLocalDisplayName(CookieSessionStore store, string? accountUserName)
    {
        var local = store.LoadNavProfileOverride(accountUserName);
        if (!string.IsNullOrWhiteSpace(local?.DisplayName))
        {
            return local!.DisplayName!.Trim();
        }

        return string.IsNullOrWhiteSpace(accountUserName) ? string.Empty : accountUserName.Trim();
    }
}