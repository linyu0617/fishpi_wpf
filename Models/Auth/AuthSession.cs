namespace FishPi.Desktop.Models.Auth;

/// <summary>
/// 当前进程内的登录态，供后续 API / WS 使用。
/// </summary>
public sealed class AuthSession
{
    public string? AccessToken { get; private set; }

    public DateTimeOffset AccessTokenExpiresAt { get; private set; }

    public string? Scope { get; private set; }

    public string? DisplayUserName { get; private set; }

    /// <summary>登录账号（userName），与消息 author.userName 对齐。</summary>
    public string? LoginUserName { get; private set; }

    public bool IsAuthenticated =>
        !string.IsNullOrEmpty(AccessToken) &&
        AccessTokenExpiresAt > DateTimeOffset.UtcNow.AddSeconds(30);

    public bool ShouldRefresh(TimeSpan leadTime) =>
        !string.IsNullOrEmpty(AccessToken) &&
        DateTimeOffset.UtcNow >= AccessTokenExpiresAt - leadTime;

    public int SecondsUntilExpiry =>
        string.IsNullOrEmpty(AccessToken)
            ? 0
            : Math.Max(0, (int)(AccessTokenExpiresAt - DateTimeOffset.UtcNow).TotalSeconds);

    public void ApplyLogin(LoginData data)
    {
        AccessToken = data.AccessToken;
        Scope = data.Scope;
        AccessTokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(data.ExpiresIn, 1));
    }

    public void ApplyAccessToken(string accessToken, int expiresInSeconds)
    {
        AccessToken = accessToken;
        AccessTokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(expiresInSeconds, 1));
    }

    public void SetDisplayUserName(string? userName) => DisplayUserName = userName;

    public void SetProfile(string? loginUserName, string? displayName)
    {
        LoginUserName = string.IsNullOrWhiteSpace(loginUserName) ? null : loginUserName.Trim();
        DisplayUserName = string.IsNullOrWhiteSpace(displayName)
            ? LoginUserName
            : displayName.Trim();
    }

    public void Clear()
    {
        AccessToken = null;
        Scope = null;
        DisplayUserName = null;
        LoginUserName = null;
        AccessTokenExpiresAt = default;
    }
}