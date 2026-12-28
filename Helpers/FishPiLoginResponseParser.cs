using System.Text.Json;
using FishPi.Desktop.Models.Auth;

namespace FishPi.Desktop.Helpers;

internal static class FishPiLoginResponseParser
{
    public static bool TryParseSuccess(string content, out LoginData? data, out string? errorDetail)
    {
        data = null;
        errorDetail = null;

        if (string.IsNullOrWhiteSpace(content))
        {
            errorDetail = "响应正文为空。";
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            if (!IsSuccessCode(root))
            {
                errorDetail = ReadMsg(root);
                return false;
            }

            if (!TryGetPropertyIgnoreCase(root, "data", out var dataEl) || dataEl.ValueKind is JsonValueKind.Null)
            {
                errorDetail = "响应缺少 data 或 data 为 null。";
                return false;
            }

            string? token = null;
            if (!TryGetString(dataEl, "accessToken", out token) && !TryGetString(dataEl, "access_token", out token))
            {
                errorDetail = "响应 data 中缺少 accessToken。";
                return false;
            }

            data = new LoginData
            {
                AccessToken = token,
                TokenType = TryGetString(dataEl, "tokenType", out var tt) ? tt : null,
                Scope = TryGetString(dataEl, "scope", out var scope) ? scope : null,
                ExpiresIn = TryGetInt32(dataEl, "expiresIn", out var exp) ? exp : 0,
                RefreshExpiresIn = TryGetInt32(dataEl, "refreshExpiresIn", out var refr) ? refr : 0
            };
            return true;
        }
        catch (JsonException ex)
        {
            errorDetail = $"JSON 解析失败：{ex.Message}";
            return false;
        }
    }

    public static bool IsSuccessCode(JsonElement root)
    {
        if (!TryGetPropertyIgnoreCase(root, "code", out var codeEl))
        {
            return false;
        }

        return codeEl.ValueKind switch
        {
            JsonValueKind.Number => codeEl.TryGetInt64(out var n) && n == 0,
            JsonValueKind.String => codeEl.GetString() is "0" or "",
            _ => false
        };
    }

    private static string? ReadMsg(JsonElement root) =>
        TryGetPropertyIgnoreCase(root, "msg", out var msgEl) && msgEl.ValueKind == JsonValueKind.String
            ? msgEl.GetString()
            : null;

    private static bool TryGetPropertyIgnoreCase(JsonElement parent, string name, out JsonElement value)
    {
        foreach (var property in parent.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static bool TryGetString(JsonElement parent, string name, out string? value)
    {
        value = null;
        if (!TryGetPropertyIgnoreCase(parent, name, out var el) || el.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = el.GetString();
        return !string.IsNullOrEmpty(value);
    }

    private static bool TryGetInt32(JsonElement parent, string name, out int value)
    {
        value = 0;
        if (!TryGetPropertyIgnoreCase(parent, name, out var el))
        {
            return false;
        }

        if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out value))
        {
            return true;
        }

        if (el.ValueKind == JsonValueKind.String && int.TryParse(el.GetString(), out value))
        {
            return true;
        }

        return false;
    }
}