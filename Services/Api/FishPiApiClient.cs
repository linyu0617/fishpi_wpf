using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Api;
using FishPi.Desktop.Models.Auth;
using FishPi.Desktop.Services.Auth;
using FishPi.Desktop.Services.Http;

namespace FishPi.Desktop.Services.Api;

public sealed class FishPiApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = FishPiApiJson.Options;

    private readonly HttpClient _httpClient;
    private readonly AuthSession _session;
    private readonly AccessTokenCoordinator _accessTokenCoordinator;

    public FishPiApiClient(
        FishPiHttpClientFactory httpFactory,
        AuthSession session,
        AccessTokenCoordinator accessTokenCoordinator)
    {
        _httpClient = httpFactory.HttpClient;
        _session = session;
        _accessTokenCoordinator = accessTokenCoordinator;
    }

    public async Task<FishPiApiCallResult<string>> GetContentAsync(
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        await _accessTokenCoordinator.EnsureValidAccessTokenAsync(cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrEmpty(_session.AccessToken))
        {
            return FishPiApiCallResult<string>.Fail("访问令牌无效，请重新登录。");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, relativePath);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);

        var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            return FishPiApiCallResult<string>.Fail(
                FishPiApiErrorFormatter.FormatHttpLoginFailure<string>(response.StatusCode, content));
        }

        return FishPiApiCallResult<string>.Ok(content);
    }

    public async Task<FishPiApiCallResult<T>> GetAsync<T>(
        string relativePath,
        CancellationToken cancellationToken = default)
        where T : class
    {
        await _accessTokenCoordinator.EnsureValidAccessTokenAsync(cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrEmpty(_session.AccessToken))
        {
            return FishPiApiCallResult<T>.Fail("访问令牌无效，请重新登录。");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, relativePath);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);

        var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            var (businessCode, _) = TryReadApiErrorCode(content);
            return FishPiApiCallResult<T>.Fail(
                FishPiApiErrorFormatter.FormatHttpLoginFailure<T>(response.StatusCode, content),
                businessCode,
                (int)response.StatusCode);
        }

        FishPiApiResponse<T>? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<FishPiApiResponse<T>>(content, JsonOptions);
        }
        catch (JsonException ex)
        {
            return FishPiApiCallResult<T>.Fail($"解析响应失败：{ex.Message}");
        }

        if (envelope?.IsSuccess == true)
        {
            return FishPiApiCallResult<T>.Ok(envelope.Data);
        }

        using (var doc = JsonDocument.Parse(content))
        {
            if (FishPiLoginResponseParser.IsSuccessCode(doc.RootElement))
            {
                try
                {
                    var dataOnly = JsonSerializer.Deserialize<FishPiApiResponse<T>>(content, JsonOptions);
                    if (dataOnly?.Data is not null)
                    {
                        return FishPiApiCallResult<T>.Ok(dataOnly.Data);
                    }
                }
                catch
                {
                    // fallback below
                }
            }
        }

        var detail = FishPiApiErrorFormatter.FormatHttpLoginFailure<T>(HttpStatusCode.OK, content, envelope);
        return FishPiApiCallResult<T>.Fail(
            string.IsNullOrWhiteSpace(envelope?.Msg) ? detail : envelope!.Msg!,
            envelope?.CodeAsString,
            (int)response.StatusCode);
    }

    public Task<FishPiApiCallResult<T>> PostJsonAsync<T>(
        string relativePath,
        object body,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
        where T : class =>
        SendJsonAsync<T>(HttpMethod.Post, relativePath, body, idempotencyKey, cancellationToken);

    public Task<FishPiApiCallResult<T>> PutJsonAsync<T>(
        string relativePath,
        object body,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
        where T : class =>
        SendJsonAsync<T>(HttpMethod.Put, relativePath, body, idempotencyKey, cancellationToken);

    private async Task<FishPiApiCallResult<T>> SendJsonAsync<T>(
        HttpMethod method,
        string relativePath,
        object body,
        string idempotencyKey,
        CancellationToken cancellationToken)
        where T : class
    {
        await _accessTokenCoordinator.EnsureValidAccessTokenAsync(cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrEmpty(_session.AccessToken))
        {
            return FishPiApiCallResult<T>.Fail("访问令牌无效，请重新登录。");
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return FishPiApiCallResult<T>.Fail("缺少 Idempotency-Key。");
        }

        using var request = new HttpRequestMessage(method, relativePath)
        {
            Content = JsonContent.Create(body, options: JsonOptions)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);

        var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        FishPiApiResponse<T>? envelope = null;
        try
        {
            envelope = JsonSerializer.Deserialize<FishPiApiResponse<T>>(content, JsonOptions);
        }
        catch (JsonException ex)
        {
            return FishPiApiCallResult<T>.Fail($"解析响应失败：{ex.Message}");
        }

        if (response.IsSuccessStatusCode && envelope?.IsSuccess == true)
        {
            return FishPiApiCallResult<T>.Ok(envelope.Data);
        }

        using (var doc = JsonDocument.Parse(content))
        {
            if (FishPiLoginResponseParser.IsSuccessCode(doc.RootElement))
            {
                var dataOnly = JsonSerializer.Deserialize<FishPiApiResponse<T>>(content, JsonOptions);
                if (dataOnly?.Data is not null)
                {
                    return FishPiApiCallResult<T>.Ok(dataOnly.Data);
                }
            }
        }

        var code = envelope?.CodeAsString;
        var detail = FishPiApiErrorFormatter.FormatHttpLoginFailure<T>(response.StatusCode, content, envelope);
        var message = !string.IsNullOrWhiteSpace(envelope?.Msg) ? envelope.Msg! : detail;

        return FishPiApiCallResult<T>.Fail(message, code, (int)response.StatusCode);
    }

    public Task<FishPiApiCallResult<T>> PostJsonEmptyAsync<T>(
        string relativePath,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
        where T : class =>
        PostJsonAsync<T>(
            relativePath,
            EmptyJsonObject.Instance,
            idempotencyKey,
            cancellationToken);

    private static (string? Code, string? Msg) TryReadApiErrorCode(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return (null, null);
        }

        try
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;
            string? code = null;
            string? msg = null;
            if (root.TryGetProperty("code", out var codeEl))
            {
                code = codeEl.ValueKind == JsonValueKind.String
                    ? codeEl.GetString()
                    : codeEl.ToString();
            }

            if (root.TryGetProperty("msg", out var msgEl))
            {
                msg = msgEl.GetString();
            }

            return (code, msg);
        }
        catch (JsonException)
        {
            return (null, null);
        }
    }

    private sealed class EmptyJsonObject
    {
        public static readonly EmptyJsonObject Instance = new();
    }
}

public readonly struct FishPiApiCallResult<T> where T : class
{
    public bool IsSuccess { get; init; }

    public T? Data { get; init; }

    public string? ErrorMessage { get; init; }

    public string? BusinessCode { get; init; }

    public int? HttpStatus { get; init; }

    public static FishPiApiCallResult<T> Ok(T? data) =>
        new() { IsSuccess = true, Data = data };

    public static FishPiApiCallResult<T> Fail(string message, string? businessCode = null, int? httpStatus = null) =>
        new() { ErrorMessage = message, BusinessCode = businessCode, HttpStatus = httpStatus };
}