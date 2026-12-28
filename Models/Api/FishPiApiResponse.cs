using System.Text.Json.Serialization;

namespace FishPi.Desktop.Models.Api;

public sealed class FishPiApiResponse<T>
{
    [JsonPropertyName("code")]
    [JsonConverter(typeof(FishPiCodeJsonConverter))]
    public object? Code { get; init; }

    [JsonPropertyName("msg")]
    public string? Msg { get; init; }

    [JsonPropertyName("data")]
    public T? Data { get; init; }

    public bool IsSuccess => Code switch
    {
        int n => n == 0,
        long n => n == 0,
        double d => d == 0,
        float f => f == 0,
        string s => s is "0" or "",
        System.Text.Json.JsonElement el when el.ValueKind == System.Text.Json.JsonValueKind.Number =>
            el.TryGetInt64(out var n) && n == 0,
        _ => false
    };

    public string? CodeAsString => Code switch
    {
        null => null,
        string s => s,
        int n => n.ToString(),
        long n => n.ToString(),
        _ => Code.ToString()
    };
}