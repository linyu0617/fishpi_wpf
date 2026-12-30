using System.Text.Json;
using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.Helpers;

public static class RedPacketCardReader
{
    public static RedPacketCardSnapshot Read(ChatMessageDto message)
    {
        var card = message.Card;
        var type = ReadString(card, "type") ?? "unknown";
        var blessing = ReadString(card, "message")
                       ?? ChatMessageFieldReaders.ReadRedPacketSummary(card)
                       ?? ChatMessageContentReader.ReadContentElement(message.Content)
                       ?? RedPacketRules.DefaultMessage;

        return new RedPacketCardSnapshot
        {
            Type = type.Trim(),
            Message = string.IsNullOrWhiteSpace(blessing) ? RedPacketRules.DefaultMessage : blessing.Trim(),
            Money = ReadInt(card, "money"),
            PoolPoints = ReadInt(card, "poolPoints"),
            Count = ReadInt(card, "count") ?? 0,
            Got = ReadInt(card, "got") ?? 0,
            SkinId = ReadString(card, "redPacketSkinId"),
        };
    }

    public static string? ReadString(JsonElement card, string propertyName)
    {
        if (!TryGetProperty(card, propertyName, out var el))
        {
            return null;
        }

        return el.ValueKind switch
        {
            JsonValueKind.String => el.GetString(),
            JsonValueKind.Number => el.ToString(),
            _ => null,
        };
    }

    public static int? ReadInt(JsonElement card, string propertyName)
    {
        if (!TryGetProperty(card, propertyName, out var el))
        {
            return null;
        }

        if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var number))
        {
            return number;
        }

        if (el.ValueKind == JsonValueKind.String &&
            int.TryParse(el.GetString(), out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static bool TryGetProperty(JsonElement card, string propertyName, out JsonElement value)
    {
        value = default;
        if (card.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (card.TryGetProperty(propertyName, out value))
        {
            return true;
        }

        foreach (var prop in card.EnumerateObject())
        {
            if (string.Equals(prop.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }

        return false;
    }
}
