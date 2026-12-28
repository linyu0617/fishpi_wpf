using System.Text.Json;
using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.Helpers;

internal static class ChatMessageFieldReaders
{
    public static string? ReadRedPacketSummary(JsonElement card)
    {
        var msg = ReadCardString(card, "message");
        return string.IsNullOrWhiteSpace(msg) ? null : msg;
    }

    public static string? ReadWeatherSummary(JsonElement card)
    {
        var date = ReadCardString(card, "date");
        var max = ReadCardString(card, "max");
        var min = ReadCardString(card, "min");
        if (string.IsNullOrWhiteSpace(date))
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(max) || string.IsNullOrWhiteSpace(min)
            ? date
            : $"{date} {max}/{min}℃";
    }

    public static string? ReadMusicSummary(JsonElement card)
    {
        var title = ReadCardString(card, "title");
        var from = ReadCardString(card, "from");
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(from) ? title : $"{title} — {from}";
    }

    public static string? ReadCardString(JsonElement card, string propertyName)
    {
        if (card.ValueKind != JsonValueKind.Object ||
            !card.TryGetProperty(propertyName, out var el))
        {
            return null;
        }

        return el.ValueKind == JsonValueKind.String ? el.GetString() : null;
    }
}