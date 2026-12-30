namespace FishPi.Desktop.Models.Chat;

public sealed class ScheduledChatMessage
{
    public required DateTime SendAtLocal { get; init; }

    public required string Text { get; init; }

    public required string IdempotencyKey { get; init; }

    public string? ReplyToMessageId { get; init; }
}