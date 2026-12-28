using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.Helpers;

public sealed class FlexibleStringJsonConverter : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.Number when reader.TryGetInt64(out var n) => n.ToString(CultureInfo.InvariantCulture),
            JsonTokenType.Null => null,
            JsonTokenType.True => "true",
            JsonTokenType.False => "false",
            _ => throw new JsonException($"无法将 {reader.TokenType} 转为字符串。"),
        };
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}

public sealed class FlexibleUnixMsJsonConverter : JsonConverter<long>
{
    public override long Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Number:
                if (reader.TryGetInt64(out var n))
                {
                    return n;
                }

                break;
            case JsonTokenType.String:
                var s = reader.GetString();
                if (string.IsNullOrWhiteSpace(s))
                {
                    return 0;
                }

                if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                {
                    return parsed;
                }

                if (DateTimeOffset.TryParse(
                        s,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeLocal,
                        out var dto))
                {
                    return dto.ToUnixTimeMilliseconds();
                }

                if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dt))
                {
                    return new DateTimeOffset(dt).ToUnixTimeMilliseconds();
                }

                return 0;
        }

        return 0;
    }

    public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value);
}

public sealed class FlexibleChatAuthorJsonConverter : JsonConverter<ChatAuthorDto?>
{
    public override ChatAuthorDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.String:
                var name = reader.GetString();
                return string.IsNullOrWhiteSpace(name)
                    ? null
                    : new ChatAuthorDto { UserName = name, UserNickname = name };
            case JsonTokenType.StartObject:
                return ParseAuthorObject(ref reader);
            default:
                reader.Skip();
                return null;
        }
    }

    public override void Write(Utf8JsonWriter writer, ChatAuthorDto? value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, options);

    private static ChatAuthorDto? ParseAuthorObject(ref Utf8JsonReader reader)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var el = doc.RootElement;
        if (el.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        static string? Str(JsonElement obj, string name) =>
            obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
                ? v.GetString()
                : null;

        var userName = Str(el, "userName") ?? Str(el, "username");
        var userNickname = Str(el, "userNickname") ?? Str(el, "nickname");
        var nickname = Str(el, "nickname");
        var displayName = Str(el, "displayName");

        if (string.IsNullOrWhiteSpace(userName) &&
            string.IsNullOrWhiteSpace(userNickname) &&
            string.IsNullOrWhiteSpace(nickname) &&
            string.IsNullOrWhiteSpace(displayName))
        {
            return null;
        }

        static string? OrNull(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        return new ChatAuthorDto
        {
            UserName = OrNull(userName),
            UserNickname = OrNull(userNickname),
            Nickname = OrNull(nickname),
            DisplayName = OrNull(displayName),
        };
    }
}