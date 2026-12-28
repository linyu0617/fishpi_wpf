namespace FishPi.Desktop.Models.Chat;

public sealed class ChatSendResult
{
    public bool IsSuccess { get; init; }

    public bool RequiresConfirmation { get; init; }

    public string? MessageId { get; init; }

    public string? ErrorMessage { get; init; }

    public static ChatSendResult Ok(string? messageId) =>
        new() { IsSuccess = true, MessageId = messageId };

    public static ChatSendResult NeedConfirmation(string? detail) =>
        new() { RequiresConfirmation = true, ErrorMessage = detail };

    public static ChatSendResult Fail(string message) =>
        new() { ErrorMessage = message };
}