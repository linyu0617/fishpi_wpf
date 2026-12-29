using System.Text.Json.Serialization;

namespace FishPi.Desktop.Models.Media;

public sealed class UploadTicketData
{
    [JsonPropertyName("ticket")]
    public string? Ticket { get; init; }

    [JsonPropertyName("uploadURL")]
    public string? UploadURL { get; init; }

    [JsonPropertyName("tokenType")]
    public string? TokenType { get; init; }

    [JsonPropertyName("fieldName")]
    public string? FieldName { get; init; }
}