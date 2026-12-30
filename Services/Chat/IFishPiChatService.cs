using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.Services.Chat;

public interface IFishPiChatService
{
    Task<ChatRoomSnapshot> LoadRoomSnapshotAsync(int messageSize = 30, CancellationToken cancellationToken = default);

  /// <summary>拉取消息；<paramref name="afterMessageId"/> 不为空时只取该 ID 之后的新消息。</summary>
    Task<ChatMessagesFetchResult> GetMessagesAsync(
        int size = 50,
        string? afterMessageId = null,
        CancellationToken cancellationToken = default);

    Task<ChatSendResult> SendMessageAsync(
        string content,
        string idempotencyKey,
        CancellationToken cancellationToken = default,
        string? replyToMessageId = null);

    Task<IReadOnlyList<ChatUserBriefDto>> GetOnlineUsersAsync(CancellationToken cancellationToken = default);

    Task<ChatTopicUpdateResult> UpdateTopicAsync(
        string topicText,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}