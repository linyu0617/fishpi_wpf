using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Notifications;

namespace FishPi.Desktop.Services.Notifications;

public sealed class NotificationsFetchResult
{
    public bool IsSuccess { get; init; }

    public IReadOnlyList<NotificationItemDto> Items { get; init; } = Array.Empty<NotificationItemDto>();

    public string? ErrorMessage { get; init; }

    public bool HasMore { get; init; }

    public static NotificationsFetchResult Ok(IReadOnlyList<NotificationItemDto> items, bool hasMore = false) =>
        new() { IsSuccess = true, Items = items, HasMore = hasMore };

    public static NotificationsFetchResult Fail(string message) =>
        new() { ErrorMessage = message };
}

public interface IFishPiNotificationService
{
    Task<NotificationsFetchResult> GetNotificationsAsync(
        string apiType,
        int page = 1,
        int size = 40,
        CancellationToken cancellationToken = default);

    Task<NotificationsFetchResult> GetNotificationsForChannelAsync(
        NotificationChannelDefinition channel,
        int page = 1,
        int size = 40,
        CancellationToken cancellationToken = default);

    Task<NotificationsFetchResult> GetAllNotificationsForChannelAsync(
        NotificationChannelDefinition channel,
        int maxPages = 4,
        int pageSize = 50,
        CancellationToken cancellationToken = default);

    Task<NotificationUnreadCountData?> GetUnreadCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>将某类通知标为已读（需 notifications.write）。</summary>
    Task<bool> MarkChannelReadAsync(
        string apiType,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}