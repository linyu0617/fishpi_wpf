using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Models.Messages;

namespace FishPi.Desktop.Services.Messages;

public interface IFishPiPrivateMessageService
{
    Task<ConversationsFetchResult> GetConversationsAsync(
        int page = 1,
        int size = 50,
        CancellationToken cancellationToken = default);

    Task<PrivateConversationDto?> GetConversationAsync(
        string peerId,
        CancellationToken cancellationToken = default);

    Task<PrivateMessagesFetchResult> GetMessagesAsync(
        string peerId,
        int size = 40,
        string? beforeMessageId = null,
        string? afterMessageId = null,
        CancellationToken cancellationToken = default);

    Task<ChatSendResult> SendMessageAsync(
        string peerId,
        string content,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<bool> MarkConversationReadAsync(
        string peerId,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<int?> GetUnreadCountAsync(CancellationToken cancellationToken = default);
}