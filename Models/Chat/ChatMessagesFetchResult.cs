namespace FishPi.Desktop.Models.Chat;

public sealed class ChatMessagesFetchResult
{
    public bool IsSuccess { get; init; }

    public string? ErrorMessage { get; init; }

    public IReadOnlyList<ChatMessageDto> Messages { get; init; } = Array.Empty<ChatMessageDto>();

    public bool HasMore { get; init; }
}