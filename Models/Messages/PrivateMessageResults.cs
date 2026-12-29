namespace FishPi.Desktop.Models.Messages;

public sealed class ConversationsFetchResult
{
    public bool IsSuccess { get; init; }

    public string? ErrorMessage { get; init; }

    public IReadOnlyList<PrivateConversationDto> Conversations { get; init; } = Array.Empty<PrivateConversationDto>();

    public static ConversationsFetchResult Ok(IReadOnlyList<PrivateConversationDto> list) =>
        new() { IsSuccess = true, Conversations = list };

    public static ConversationsFetchResult Fail(string message) =>
        new() { ErrorMessage = message };
}

public sealed class PrivateMessagesFetchResult
{
    public bool IsSuccess { get; init; }

    public string? ErrorMessage { get; init; }

    public IReadOnlyList<PrivateMessageDto> Messages { get; init; } = Array.Empty<PrivateMessageDto>();

    public bool HasMore { get; init; }

    public static PrivateMessagesFetchResult Ok(IReadOnlyList<PrivateMessageDto> messages, bool hasMore) =>
        new() { IsSuccess = true, Messages = messages, HasMore = hasMore };

    public static PrivateMessagesFetchResult Fail(string message) =>
        new() { ErrorMessage = message };
}