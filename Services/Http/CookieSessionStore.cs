using System.IO;
using System.Net;
using System.Text.Json;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Options;

namespace FishPi.Desktop.Services.Http;

public sealed class CookieSessionStore
{
    private readonly FishPiOptions _options;
    private readonly string _cookiesFilePath;
    private readonly string _settingsFilePath;

    public CookieSessionStore(FishPiOptions options)
    {
        _options = options;
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            _options.AppDataFolderName);
        Directory.CreateDirectory(root);
        _cookiesFilePath = Path.Combine(root, "cookies.json");
        _settingsFilePath = Path.Combine(root, "settings.json");
    }

    public Uri BaseUri => new(_options.BaseUrl.TrimEnd('/') + "/");

    public void LoadInto(CookieContainer container)
    {
        if (!File.Exists(_cookiesFilePath))
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(_cookiesFilePath);
            var stored = JsonSerializer.Deserialize<List<StoredCookie>>(json);
            if (stored is null)
            {
                return;
            }

            foreach (var c in stored)
            {
                if (string.IsNullOrWhiteSpace(c.Name))
                {
                    continue;
                }

                var cookie = new Cookie(c.Name, c.Value ?? string.Empty, c.Path ?? "/", c.Domain ?? BaseUri.Host);
                if (c.ExpiresUtc is not null)
                {
                    cookie.Expires = c.ExpiresUtc.Value.UtcDateTime;
                }

                container.Add(BaseUri, cookie);
            }
        }
        catch
        {
            // 损坏的缓存忽略，用户重新登录即可。
        }
    }

    public void SaveFrom(CookieContainer container)
    {
        var cookies = container.GetCookies(BaseUri)
            .Cast<Cookie>()
            .Select(c => new StoredCookie(
                c.Name,
                c.Value,
                c.Path,
                c.Domain,
                c.Expires == DateTime.MinValue ? null : new DateTimeOffset(c.Expires.ToUniversalTime())))
            .ToList();

        var json = JsonSerializer.Serialize(cookies);
        File.WriteAllText(_cookiesFilePath, json);
    }

    public void ClearCookies()
    {
        if (File.Exists(_cookiesFilePath))
        {
            File.Delete(_cookiesFilePath);
        }
    }

    public string? LoadRememberedUserName() => LoadSettings()?.RememberedUserName;

    public string? LoadRememberedPassword()
    {
        var protectedValue = LoadSettings()?.ProtectedPassword;
        return SecretProtector.Unprotect(protectedValue);
    }

    public void SaveRememberedUserName(string? userName) =>
        SaveRememberedCredentials(userName, password: null, updatePassword: false);

    public void SaveRememberedCredentials(string? userName, string? password)
    {
        SaveRememberedCredentials(userName, password, updatePassword: password is not null);
    }

    public void ClearRememberedCredentials()
    {
        var settings = LoadSettings() ?? new UserSettings();
        settings.RememberedUserName = null;
        settings.ProtectedPassword = null;
        File.WriteAllText(_settingsFilePath, JsonSerializer.Serialize(settings));
    }

    public LocalNavProfileOverride? LoadNavProfileOverride(string? accountUserName)
    {
        var key = NormalizeAccountKey(accountUserName);
        var settings = LoadSettings();
        if (settings?.NavProfileByAccount is null ||
            !settings.NavProfileByAccount.TryGetValue(key, out var entry))
        {
            return null;
        }

        return entry;
    }

    public void SaveNavProfileOverride(
        string? accountUserName,
        string? displayName,
        string? orgName,
        string? phoneTail)
    {
        var key = NormalizeAccountKey(accountUserName);
        var settings = LoadSettings() ?? new UserSettings();
        settings.NavProfileByAccount ??= new Dictionary<string, LocalNavProfileOverride>(StringComparer.OrdinalIgnoreCase);

        var trimmedName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
        var trimmedOrg = string.IsNullOrWhiteSpace(orgName) ? null : orgName.Trim();
        var trimmedPhone = string.IsNullOrWhiteSpace(phoneTail) ? null : phoneTail.Trim();

        if (trimmedName is null && trimmedOrg is null && trimmedPhone is null)
        {
            settings.NavProfileByAccount.Remove(key);
        }
        else
        {
            settings.NavProfileByAccount[key] = new LocalNavProfileOverride
            {
                DisplayName = trimmedName,
                OrgName = trimmedOrg,
                PhoneTail = trimmedPhone,
            };
        }

        File.WriteAllText(_settingsFilePath, JsonSerializer.Serialize(settings));
    }

    public LocalSessionListEntry? LoadSessionListEntry(string? accountUserName, string sessionKey)
    {
        var accountKey = NormalizeAccountKey(accountUserName);
        if (string.IsNullOrWhiteSpace(sessionKey))
        {
            return null;
        }

        var settings = LoadSettings();
        if (settings?.SessionListByAccount is null ||
            !settings.SessionListByAccount.TryGetValue(accountKey, out var bySession) ||
            !bySession.TryGetValue(sessionKey, out var entry))
        {
            return null;
        }

        return entry;
    }

    public void SaveSessionListEntry(string? accountUserName, string sessionKey, LocalSessionListEntry? entry)
    {
        if (string.IsNullOrWhiteSpace(sessionKey))
        {
            return;
        }

        var accountKey = NormalizeAccountKey(accountUserName);
        var settings = LoadSettings() ?? new UserSettings();
        settings.SessionListByAccount ??=
            new Dictionary<string, Dictionary<string, LocalSessionListEntry>>(StringComparer.OrdinalIgnoreCase);

        if (!settings.SessionListByAccount.TryGetValue(accountKey, out var bySession))
        {
            bySession = new Dictionary<string, LocalSessionListEntry>(StringComparer.Ordinal);
            settings.SessionListByAccount[accountKey] = bySession;
        }

        if (entry is null || (string.IsNullOrWhiteSpace(entry.CustomTitle) && !entry.IsPinned))
        {
            bySession.Remove(sessionKey);
            if (bySession.Count == 0)
            {
                settings.SessionListByAccount.Remove(accountKey);
            }
        }
        else
        {
            bySession[sessionKey] = entry;
        }

        File.WriteAllText(_settingsFilePath, JsonSerializer.Serialize(settings));
    }

    public LocalComposerShortcutLayout? LoadComposerShortcutLayout(string? accountUserName)
    {
        var accountKey = NormalizeAccountKey(accountUserName);
        var settings = LoadSettings();
        if (settings?.ComposerShortcutByAccount is null ||
            !settings.ComposerShortcutByAccount.TryGetValue(accountKey, out var layout))
        {
            return null;
        }

        return layout;
    }

    public void SaveComposerShortcutLayout(string? accountUserName, LocalComposerShortcutLayout layout)
    {
        var accountKey = NormalizeAccountKey(accountUserName);
        var settings = LoadSettings() ?? new UserSettings();
        settings.ComposerShortcutByAccount ??=
            new Dictionary<string, LocalComposerShortcutLayout>(StringComparer.OrdinalIgnoreCase);

        if (layout.DisplayedFeatureIds.Count == 0)
        {
            settings.ComposerShortcutByAccount.Remove(accountKey);
        }
        else
        {
            settings.ComposerShortcutByAccount[accountKey] = new LocalComposerShortcutLayout
            {
                DisplayedFeatureIds = layout.DisplayedFeatureIds.ToList(),
            };
        }

        File.WriteAllText(_settingsFilePath, JsonSerializer.Serialize(settings));
    }

    public static string NormalizeAccountKey(string? accountUserName) =>
        string.IsNullOrWhiteSpace(accountUserName) ? "_" : accountUserName.Trim().ToLowerInvariant();

    private void SaveRememberedCredentials(string? userName, string? password, bool updatePassword)
    {
        var settings = LoadSettings() ?? new UserSettings();
        if (!string.IsNullOrWhiteSpace(userName))
        {
            settings.RememberedUserName = userName.Trim();
        }

        if (updatePassword)
        {
            settings.ProtectedPassword = string.IsNullOrEmpty(password)
                ? null
                : SecretProtector.Protect(password);
        }

        File.WriteAllText(_settingsFilePath, JsonSerializer.Serialize(settings));
    }

    private UserSettings? LoadSettings()
    {
        if (!File.Exists(_settingsFilePath))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(_settingsFilePath));
        }
        catch
        {
            return null;
        }
    }

    private sealed record StoredCookie(
        string Name,
        string? Value,
        string? Path,
        string? Domain,
        DateTimeOffset? ExpiresUtc);

    private sealed class UserSettings
    {
        public string? RememberedUserName { get; set; }

        public string? ProtectedPassword { get; set; }

        public Dictionary<string, LocalNavProfileOverride>? NavProfileByAccount { get; set; }

        public Dictionary<string, Dictionary<string, LocalSessionListEntry>>? SessionListByAccount { get; set; }

        public Dictionary<string, LocalComposerShortcutLayout>? ComposerShortcutByAccount { get; set; }
    }
}

public sealed class LocalComposerShortcutLayout
{
    public List<string> DisplayedFeatureIds { get; set; } = new();
}

public sealed class LocalSessionListEntry
{
    public string? CustomTitle { get; set; }

    public bool IsPinned { get; set; }
}

public sealed class LocalNavProfileOverride
{
    public string? DisplayName { get; set; }

    public string? OrgName { get; set; }

    /// <summary>本地填写的手机尾号，4 位数字。</summary>
    public string? PhoneTail { get; set; }
}