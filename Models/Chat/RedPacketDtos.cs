using System.Text.Json.Serialization;
using FishPi.Desktop.Helpers;

namespace FishPi.Desktop.Models.Chat;

public sealed class RedPacketTypesData
{
    [JsonPropertyName("types")]
    public List<RedPacketTypeDto>? Types { get; init; }

    [JsonPropertyName("creationSupported")]
    public bool CreationSupported { get; init; }

    [JsonPropertyName("claimSupported")]
    public bool ClaimSupported { get; init; }
}

public sealed class RedPacketTypeDto
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("mayLosePoints")]
    public bool MayLosePoints { get; init; }
}

public sealed class RedPacketCreateRequest
{
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("money")]
    public int Money { get; init; }

    [JsonPropertyName("count")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Count { get; init; }

    [JsonPropertyName("recipientIds")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? RecipientIds { get; init; }

    [JsonPropertyName("message")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Message { get; init; }

    [JsonPropertyName("riskAccepted")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? RiskAccepted { get; init; }

    [JsonPropertyName("gesture")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Gesture { get; init; }
}

public sealed class RedPacketCreateData
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("createdAt")]
    [JsonConverter(typeof(FlexibleUnixMsJsonConverter))]
    public long CreatedAt { get; init; }

    [JsonPropertyName("principalPoints")]
    public int PrincipalPoints { get; init; }

    [JsonPropertyName("poolPoints")]
    public int PoolPoints { get; init; }

    [JsonPropertyName("taxPoints")]
    public int TaxPoints { get; init; }
}

public sealed class RedPacketUserDto
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("userName")]
    public string? UserName { get; init; }

    [JsonPropertyName("userNickname")]
    public string? UserNickname { get; init; }

    [JsonPropertyName("userAvatarURL")]
    public string? UserAvatarURL { get; init; }
}

public sealed class RedPacketClaimDto
{
    [JsonPropertyName("user")]
    public RedPacketUserDto? User { get; init; }

    [JsonPropertyName("amount")]
    public int Amount { get; init; }

    [JsonPropertyName("claimedAt")]
    [JsonConverter(typeof(FlexibleUnixMsJsonConverter))]
    public long ClaimedAt { get; init; }

    [JsonPropertyName("gesture")]
    public int? Gesture { get; init; }

    [JsonPropertyName("outcome")]
    public string? Outcome { get; init; }

    [JsonPropertyName("senderRefundPoints")]
    public int? SenderRefundPoints { get; init; }
}

public sealed class RedPacketCurrentUserClaimDto
{
    [JsonPropertyName("amount")]
    public int Amount { get; init; }

    [JsonPropertyName("claimedAt")]
    [JsonConverter(typeof(FlexibleUnixMsJsonConverter))]
    public long ClaimedAt { get; init; }

    [JsonPropertyName("gesture")]
    public int? Gesture { get; init; }

    [JsonPropertyName("outcome")]
    public string? Outcome { get; init; }

    [JsonPropertyName("senderRefundPoints")]
    public int? SenderRefundPoints { get; init; }
}

public sealed class RedPacketDetailData
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("money")]
    public int? Money { get; init; }

    [JsonPropertyName("count")]
    public int Count { get; init; }

    [JsonPropertyName("got")]
    public int Got { get; init; }

    [JsonPropertyName("redPacketSkinId")]
    public string? RedPacketSkinId { get; init; }

    [JsonPropertyName("principalPoints")]
    public int? PrincipalPoints { get; init; }

    [JsonPropertyName("poolPoints")]
    public int? PoolPoints { get; init; }

    [JsonPropertyName("taxPoints")]
    public int? TaxPoints { get; init; }

    [JsonPropertyName("createdAt")]
    [JsonConverter(typeof(FlexibleUnixMsJsonConverter))]
    public long CreatedAt { get; init; }

    [JsonPropertyName("sender")]
    public RedPacketUserDto? Sender { get; init; }

    [JsonPropertyName("claims")]
    public List<RedPacketClaimDto>? Claims { get; init; }

    [JsonPropertyName("currentUserClaim")]
    public RedPacketCurrentUserClaimDto? CurrentUserClaim { get; init; }

    [JsonPropertyName("recipientIds")]
    public List<string>? RecipientIds { get; init; }

    [JsonPropertyName("legacy")]
    public bool Legacy { get; init; }

    [JsonPropertyName("gesture")]
    public int? Gesture { get; init; }

    [JsonPropertyName("senderGesture")]
    public int? SenderGesture { get; init; }
}

public sealed class RedPacketClaimRequest
{
    [JsonPropertyName("riskAccepted")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? RiskAccepted { get; init; }

    [JsonPropertyName("gesture")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Gesture { get; init; }
}

public sealed class RedPacketClaimResultData
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("amount")]
    public int Amount { get; init; }

    [JsonPropertyName("claimedAt")]
    [JsonConverter(typeof(FlexibleUnixMsJsonConverter))]
    public long ClaimedAt { get; init; }

    [JsonPropertyName("gesture")]
    public int? Gesture { get; init; }

    [JsonPropertyName("outcome")]
    public string? Outcome { get; init; }

    [JsonPropertyName("senderRefundPoints")]
    public int? SenderRefundPoints { get; init; }
}

public sealed class RedPacketCardSnapshot
{
    public string Type { get; init; } = "unknown";

    public string Message { get; init; } = string.Empty;

    public int? Money { get; init; }

    public int? PoolPoints { get; init; }

    public int Count { get; init; }

    public int Got { get; init; }

    public string? SkinId { get; init; }
}

public sealed class RedPacketRecipient
{
    public required string Id { get; init; }

    public required string UserName { get; init; }

    public required string DisplayName { get; init; }

    public string ListLabel
    {
        get
        {
            if (string.IsNullOrWhiteSpace(DisplayName) ||
                string.Equals(DisplayName, UserName, StringComparison.OrdinalIgnoreCase))
            {
                return UserName;
            }

            return $"{DisplayName}  {UserName}";
        }
    }
}
