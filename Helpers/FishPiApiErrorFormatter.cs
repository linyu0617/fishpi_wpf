using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using FishPi.Desktop.Models.Api;

namespace FishPi.Desktop.Helpers;

public static class FishPiApiErrorFormatter
{

    public static string FormatHttpLoginFailure<T>(
        HttpStatusCode statusCode,
        string? responseBody,
        FishPiApiResponse<T>? envelope = null)
    {
        var lines = new List<string>
        {
            $"HTTP {(int)statusCode}（{statusCode}）"
        };

        AppendEnvelopeLines(lines, envelope, responseBody);

        if (TryIsLoginSuccessBody(responseBody))
        {
            lines.Add("提示：服务端已返回 code=0 且含 accessToken，若仍失败则是客户端解析问题（请更新版本）。");
        }

        var snippet = TrimResponseBody(responseBody);
        if (snippet is not null && !lines.Any(l => l.Contains(snippet, StringComparison.Ordinal)))
        {
            lines.Add($"响应摘要：{snippet}");
        }

        if (lines.Count == 1)
        {
            lines.Add(MapStatusHint(statusCode));
        }

        return string.Join(Environment.NewLine, lines);
    }

    public static string FormatException(Exception ex) =>
        ex switch
        {
            HttpRequestException => $"网络请求失败：{ex.Message}",
            TaskCanceledException => "请求超时或被取消，请检查网络后重试。",
            _ => $"发生错误：{ex.Message}"
        };

    private static void AppendEnvelopeLines<T>(List<string> lines, FishPiApiResponse<T>? envelope, string? responseBody)
    {
        if (envelope is not null)
        {
            if (!string.IsNullOrWhiteSpace(envelope.CodeAsString) && envelope.CodeAsString != "0")
            {
                lines.Add($"业务 code：{envelope.CodeAsString}");
            }

            if (!string.IsNullOrWhiteSpace(envelope.Msg))
            {
                lines.Add($"说明：{envelope.Msg}");
            }

            return;
        }

        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;
            if (root.TryGetProperty("code", out var codeEl))
            {
                lines.Add($"业务 code：{codeEl}");
            }

            if (root.TryGetProperty("msg", out var msgEl) &&
                msgEl.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(msgEl.GetString()))
            {
                lines.Add($"说明：{msgEl.GetString()}");
            }
        }
        catch
        {
            // 非 JSON，由响应摘要展示。
        }
    }

    private static string MapStatusHint(HttpStatusCode statusCode) =>
        statusCode switch
        {
            HttpStatusCode.Unauthorized => "提示：多为账号/密码错误或登录态无效。",
            HttpStatusCode.Forbidden => "提示：可能被拒绝访问，或需人机验证（captcha_required）。",
            HttpStatusCode.UnprocessableEntity => "提示：请求字段不合法（常见为密码格式需 32 位小写 MD5）。",
            HttpStatusCode.TooManyRequests => "提示：请求过于频繁，请稍后再试。",
            HttpStatusCode.ServiceUnavailable => "提示：服务暂时不可用。",
            _ => "提示：请根据上方 HTTP 状态与响应摘要排查。"
        };

    private static bool TryIsLoginSuccessBody(string? body) =>
        !string.IsNullOrWhiteSpace(body) && FishPiLoginResponseParser.TryParseSuccess(body, out _, out _);

    private static string? TrimResponseBody(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        var normalized = body.ReplaceLineEndings(" ").Trim();
        const int max = 280;
        if (normalized.Length <= max)
        {
            return normalized;
        }

        var sb = new StringBuilder(max + 3);
        sb.Append(normalized.AsSpan(0, max));
        sb.Append("...");
        return sb.ToString();
    }
}