using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Api;
using FishPi.Desktop.Models.Auth;
using FishPi.Desktop.Models.User;
using FishPi.Desktop.Services.Http;

namespace FishPi.Desktop.Services.Auth;

public sealed class FishPiAuthService : IFishPiAuthService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
    };

    private readonly FishPiHttpClientFactory _httpFactory;
    private readonly CookieSessionStore _cookieStore;
    private readonly AuthSession _session;

    public FishPiAuthService(
        FishPiHttpClientFactory httpFactory,
        CookieSessionStore cookieStore,
        AuthSession session)
    {
        _httpFactory = httpFactory;
        _cookieStore = cookieStore;
        _session = session;
    }

    public bool IsAuthenticated => _session.IsAuthenticated;

    public async Task<LoginAttemptResult> LoginAsync(
        string nameOrEmail,
        string password,
        string? mfaCode = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nameOrEmail))
        {
            return LoginAttemptResult.Failed("请输入用户名或邮箱。");
        }

        if (string.IsNullOrEmpty(password))
        {
            return LoginAttemptResult.Failed("请输入密码。");
        }

        var body = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["nameOrEmail"] = nameOrEmail.Trim(),
            ["userPassword"] = PasswordHasher.ToFishPiMd5(password)
        };

        if (!string.IsNullOrWhiteSpace(mfaCode))
        {
            body["mfaCode"] = mfaCode.Trim();
        }

        try
        {
            return await SendLoginAsync(body, nameOrEmail.Trim(), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return LoginAttemptResult.Failed(FishPiApiErrorFormatter.FormatException(ex));
        }
    }

    public async Task<LoginAttemptResult> TryRestoreSessionAsync(CancellationToken cancellationToken = default)
    {
        var ok = await RefreshAccessTokenAsync(cancellationToken).ConfigureAwait(false);
        if (!ok)
        {
            return LoginAttemptResult.Failed("登录已过期，请重新登录。");
        }

        await LoadMeAsync(cancellationToken).ConfigureAwait(false);
        return LoginAttemptResult.Success("已恢复登录。");
    }

    public async Task<bool> RefreshAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        var client = _httpFactory.HttpClient;

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/v3/auth/refresh")
        {
            Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
        };

        var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _session.Clear();
            return false;
        }

        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        if (FishPiLoginResponseParser.TryParseSuccess(content, out var refreshed, out _))
        {
            _session.ApplyLogin(refreshed!);
            _cookieStore.SaveFrom(_httpFactory.CookieContainer);
            return true;
        }

        var envelope = JsonSerializer.Deserialize<FishPiApiResponse<LoginData>>(content, JsonOptions);
        if (envelope?.IsSuccess == true && !string.IsNullOrEmpty(envelope.Data?.AccessToken))
        {
            _session.ApplyLogin(envelope.Data);
            _cookieStore.SaveFrom(_httpFactory.CookieContainer);
            return true;
        }

        return false;
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        var client = _httpFactory.HttpClient;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/v3/auth/logout")
            {
                Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
            };
            await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // 本地退出不依赖服务端成功。
        }

        _session.Clear();
        _cookieStore.ClearCookies();
    }

    private async Task<LoginAttemptResult> SendLoginAsync(
        Dictionary<string, string> body,
        string rememberedUserName,
        CancellationToken cancellationToken)
    {
        var client = _httpFactory.HttpClient;

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/v3/auth/login")
        {
            Content = JsonContent.Create(body, options: JsonOptions)
        };

        var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        FishPiApiResponse<LoginData>? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<FishPiApiResponse<LoginData>>(content, JsonOptions);
        }
        catch (JsonException)
        {
            return LoginAttemptResult.Failed(
                FishPiApiErrorFormatter.FormatHttpLoginFailure<LoginData>(response.StatusCode, content));
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            if (envelope?.CodeAsString == "captcha_required")
            {
                var detail = FishPiApiErrorFormatter.FormatHttpLoginFailure(response.StatusCode, content, envelope);
                return LoginAttemptResult.CaptchaRequired(detail);
            }
        }

        if (envelope?.CodeAsString == "mfa_required")
        {
            return LoginAttemptResult.MfaRequired(
                FishPiApiErrorFormatter.FormatHttpLoginFailure(response.StatusCode, content, envelope));
        }

        if (FishPiLoginResponseParser.TryParseSuccess(content, out var loginData, out _))
        {
            _session.ApplyLogin(loginData!);
            _cookieStore.SaveFrom(_httpFactory.CookieContainer);
            await LoadMeAsync(cancellationToken).ConfigureAwait(false);
            var who = _session.DisplayUserName ?? UserNameFromBody(body);
            var exp = loginData!.ExpiresIn;
            return LoginAttemptResult.Success(
                $"登录成功。{Environment.NewLine}当前用户：{who}{Environment.NewLine}令牌有效期：{exp} 秒");
        }

        if (envelope?.IsSuccess == true && !string.IsNullOrEmpty(envelope.Data?.AccessToken))
        {
            _session.ApplyLogin(envelope.Data);
            _cookieStore.SaveFrom(_httpFactory.CookieContainer);
            await LoadMeAsync(cancellationToken).ConfigureAwait(false);
            var who = _session.DisplayUserName ?? UserNameFromBody(body);
            return LoginAttemptResult.Success($"登录成功。{Environment.NewLine}当前用户：{who}");
        }

        return LoginAttemptResult.Failed(
            FishPiApiErrorFormatter.FormatHttpLoginFailure(response.StatusCode, content, envelope));
    }

    private async Task LoadMeAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_session.AccessToken))
        {
            return;
        }

        var client = _httpFactory.HttpClient;
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/v3/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);

        var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return;
        }

        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var envelope = JsonSerializer.Deserialize<FishPiApiResponse<MeData>>(content, JsonOptions);
        if (envelope?.Data is null)
        {
            return;
        }

        var display = string.IsNullOrWhiteSpace(envelope.Data.UserNickname)
            ? envelope.Data.UserName
            : envelope.Data.UserNickname;
        _session.SetProfile(envelope.Data.UserName, display);
    }

    private static string UserNameFromBody(Dictionary<string, string> body) =>
        body.TryGetValue("nameOrEmail", out var name) ? name : "(未知)";
}