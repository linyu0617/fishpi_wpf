using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FishPi.Desktop.Models.Api;
using FishPi.Desktop.Models.Auth;
using FishPi.Desktop.Models.Media;
using FishPi.Desktop.Services.Api;
using FishPi.Desktop.Services.Auth;
using FishPi.Desktop.Services.Http;

namespace FishPi.Desktop.Services.Media;

public sealed class FishPiUploadService : IFishPiUploadService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly HttpClient _fishPiHttp;
    private readonly HttpClient _uploadHttp;
    private readonly AuthSession _session;
    private readonly AccessTokenCoordinator _accessTokenCoordinator;

    public FishPiUploadService(
        FishPiHttpClientFactory httpFactory,
        AuthSession session,
        AccessTokenCoordinator accessTokenCoordinator)
    {
        _fishPiHttp = httpFactory.HttpClient;
        _session = session;
        _accessTokenCoordinator = accessTokenCoordinator;
        _uploadHttp = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
    }

    public async Task<string> UploadPngAsync(
        byte[] pngBytes,
        string multipartFileName,
        CancellationToken cancellationToken = default)
    {
        if (pngBytes.Length == 0)
        {
            throw new InvalidOperationException("截图内容为空。");
        }

        var ticket = await RequestTicketAsync(cancellationToken).ConfigureAwait(false);
        var credential = ticket.Ticket?.Trim() ?? throw new InvalidOperationException("上传票据无效。");
        var uploadUrl = ticket.UploadURL?.Trim() ?? throw new InvalidOperationException("上传地址无效。");
        var fieldName = string.IsNullOrWhiteSpace(ticket.FieldName) ? "file" : ticket.FieldName;

        if (!Uri.TryCreate(uploadUrl, UriKind.Absolute, out var targetUri)
            || targetUri.Scheme is not "https" and not "http")
        {
            throw new InvalidOperationException("上传地址格式不正确。");
        }

        using var form = new MultipartFormDataContent();
        var part = new ByteArrayContent(pngBytes);
        part.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(part, fieldName, multipartFileName);

        using var request = new HttpRequestMessage(HttpMethod.Post, targetUri) { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential);

        using var response = await _uploadHttp.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if ((int)response.StatusCode == 413)
        {
            throw new InvalidOperationException("截图文件过大，请缩小选区后重试。");
        }

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (root.TryGetProperty("code", out var codeEl))
        {
            var code = codeEl.ValueKind == JsonValueKind.Number ? codeEl.GetInt32() : -1;
            if (code != 0)
            {
                var msg = root.TryGetProperty("msg", out var msgEl) && msgEl.ValueKind == JsonValueKind.String
                    ? msgEl.GetString()
                    : null;
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(msg) ? "图床上传失败。" : msg);
            }
        }

        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException("图床响应不正确。");
        }

        if (!data.TryGetProperty("succMap", out var succMap) || succMap.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException("图床未返回图片地址。");
        }

        foreach (var prop in succMap.EnumerateObject())
        {
            if (prop.Value.ValueKind == JsonValueKind.String)
            {
                var url = prop.Value.GetString();
                if (!string.IsNullOrWhiteSpace(url) && url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    return url;
                }
            }
        }

        throw new InvalidOperationException("图床上传失败，请稍后重试。");
    }

    private async Task<UploadTicketData> RequestTicketAsync(CancellationToken cancellationToken)
    {
        await _accessTokenCoordinator.EnsureValidAccessTokenAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrEmpty(_session.AccessToken))
        {
            throw new InvalidOperationException("访问令牌无效，请重新登录。");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/v3/uploads/tickets")
        {
            Content = JsonContent.Create(new { }, options: JsonOptions),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);

        using var response = await _fishPiHttp.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException("获取上传票据失败。");
        }

        FishPiApiResponse<UploadTicketData>? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<FishPiApiResponse<UploadTicketData>>(content, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"解析上传票据失败：{ex.Message}");
        }

        if (envelope?.IsSuccess != true || envelope.Data is null)
        {
            throw new InvalidOperationException(envelope?.Msg ?? "获取上传票据失败。");
        }

        return envelope.Data;
    }
}