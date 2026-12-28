using System.Text.Json;
using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.Helpers;

/// <summary>在强类型反序列化失败或列表为空时，逐条解析消息列表。</summary>
internal static class ChatMessagesJsonParser
{
    private static readonly JsonSerializerOptions Options = FishPiApiJson.Options;

    public static List<ChatMessageDto> TryParseListFromEnvelope(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!FishPiLoginResponseParser.IsSuccessCode(root))
            {
                return new List<ChatMessageDto>();
            }

            if (!TryGetPropertyIgnoreCase(root, "data", out var data))
            {
                return new List<ChatMessageDto>();
            }

            return ParseListFromData(data);
        }
        catch
        {
            return new List<ChatMessageDto>();
        }
    }

    public static List<ChatMessageDto> ParseListFromData(JsonElement data)
    {
        if (!TryGetListArray(data, out var array))
        {
            return new List<ChatMessageDto>();
        }

        var result = new List<ChatMessageDto>();
        foreach (var item in array.EnumerateArray())
        {
            try
            {
                var dto = item.Deserialize<ChatMessageDto>(Options);
                if (dto is not null)
                {
                    result.Add(dto);
                }
            }
            catch
            {
                // 单条坏数据跳过，避免整页丢失。
            }
        }

        return result;
    }

    private static bool TryGetListArray(JsonElement data, out JsonElement array)
    {
        foreach (var name in new[] { "list", "items", "messages" })
        {
            if (TryGetPropertyIgnoreCase(data, name, out var el) && el.ValueKind == JsonValueKind.Array)
            {
                array = el;
                return true;
            }
        }

        if (data.ValueKind == JsonValueKind.Array)
        {
            array = data;
            return true;
        }

        array = default;
        return false;
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement parent, string name, out JsonElement value)
    {
        if (parent.ValueKind != JsonValueKind.Object)
        {
            value = default;
            return false;
        }

        foreach (var prop in parent.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }

        value = default;
        return false;
    }
}

internal static class FishPiApiJson
{
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
        };
        // 勿全局注册 FlexibleChatAuthorJsonConverter，否则会与 Author 属性级转换器递归。
        options.Converters.Add(new FlexibleStringJsonConverter());
        options.Converters.Add(new FlexibleUnixMsJsonConverter());
        return options;
    }
}