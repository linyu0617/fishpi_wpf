using System.Text.Json;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Notifications;
using FishPi.Desktop.Services.Api;

namespace FishPi.Desktop.Services.Notifications;

public sealed class FishPiNotificationService : IFishPiNotificationService
{
    private readonly FishPiApiClient _api;

    public FishPiNotificationService(FishPiApiClient api) => _api = api;

    public async Task<NotificationsFetchResult> GetNotificationsAsync(
        string apiType,
        int page = 1,
        int size = 40,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiType))
        {
            return NotificationsFetchResult.Fail("通知类型无效。");
        }

        var clampedSize = Math.Clamp(size, 1, 50);
        var clampedPage = Math.Max(1, page);
        var path =
            $"api/v3/me/notifications?type={Uri.EscapeDataString(apiType.Trim())}&p={clampedPage}&size={clampedSize}";

        var response = await _api.GetAsync<NotificationListData>(path, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccess)
        {
            if (IsNotFound(response))
            {
                return NotificationsFetchResult.Ok(Array.Empty<NotificationItemDto>());
            }

            return NotificationsFetchResult.Fail(response.ErrorMessage ?? "读取通知失败。");
        }

        var list = response.Data?.EffectiveList ?? Array.Empty<NotificationItemDto>();
        if (list.Count == 0)
        {
            var fallback = await TryParseListFromRawAsync(path, cancellationToken).ConfigureAwait(false);
            if (fallback.Count > 0)
            {
                list = fallback;
            }
        }

        var hasMore = response.Data?.Pagination is { } pagination
            ? pagination.Page * pagination.Size < pagination.Total
            : list.Count >= clampedSize;

        return NotificationsFetchResult.Ok(list, hasMore);
    }

    public async Task<NotificationsFetchResult> GetNotificationsForChannelAsync(
        NotificationChannelDefinition channel,
        int page = 1,
        int size = 40,
        CancellationToken cancellationToken = default)
    {
        var merged = new List<NotificationItemDto>();
        var hasMore = false;
        string? lastError = null;

        foreach (var apiType in EnumerateChannelApiTypes(channel))
        {
            var slice = await GetNotificationsAsync(apiType, page, size, cancellationToken).ConfigureAwait(false);
            if (!slice.IsSuccess)
            {
                lastError = slice.ErrorMessage;
                continue;
            }

            merged.AddRange(slice.Items);
            hasMore |= slice.HasMore;
        }

        if (merged.Count == 0 && lastError is not null)
        {
            return NotificationsFetchResult.Fail(lastError);
        }

        var distinct = DeduplicateNotifications(merged);
        return NotificationsFetchResult.Ok(distinct, hasMore);
    }

    public async Task<NotificationsFetchResult> GetAllNotificationsForChannelAsync(
        NotificationChannelDefinition channel,
        int maxPages = 4,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var clampedPages = Math.Clamp(maxPages, 1, 8);
        var clampedSize = Math.Clamp(pageSize, 1, 50);
        var merged = new List<NotificationItemDto>();
        string? lastError = null;

        foreach (var apiType in EnumerateChannelApiTypes(channel))
        {
            for (var page = 1; page <= clampedPages; page++)
            {
                var slice = await GetNotificationsAsync(apiType, page, clampedSize, cancellationToken)
                    .ConfigureAwait(false);
                if (!slice.IsSuccess)
                {
                    lastError = slice.ErrorMessage;
                    break;
                }

                if (slice.Items.Count == 0)
                {
                    break;
                }

                merged.AddRange(slice.Items);
                if (!slice.HasMore)
                {
                    break;
                }
            }
        }

        if (merged.Count == 0 && lastError is not null)
        {
            return NotificationsFetchResult.Fail(lastError);
        }

        return NotificationsFetchResult.Ok(DeduplicateNotifications(merged));
    }

    public async Task<NotificationUnreadCountData?> GetUnreadCountsAsync(CancellationToken cancellationToken = default)
    {
        var response = await _api
            .GetAsync<NotificationUnreadCountData>(
                "api/v3/me/notifications/unread-count",
                cancellationToken)
            .ConfigureAwait(false);

        if (response.IsSuccess && response.Data is not null)
        {
            return response.Data;
        }

        var raw = await _api
            .GetContentAsync("api/v3/me/notifications/unread-count", cancellationToken)
            .ConfigureAwait(false);
        if (!raw.IsSuccess || string.IsNullOrWhiteSpace(raw.Data))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(raw.Data);
            var dataEl = doc.RootElement;
            if (dataEl.TryGetProperty("data", out var wrapped))
            {
                dataEl = wrapped;
            }

            return JsonSerializer.Deserialize<NotificationUnreadCountData>(dataEl.GetRawText(), FishPiApiJson.Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public async Task<bool> MarkChannelReadAsync(
        string apiType,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiType))
        {
            return false;
        }

        var type = apiType.Trim();
        var body = new NotificationMarkReadRequest { Type = type };

        foreach (var path in new[]
                 {
                     "api/v3/me/notifications/read",
                     "api/v3/me/notifications/make-read",
                 })
        {
            var response = await _api
                .PostJsonAsync<NotificationMarkReadData>(path, body, idempotencyKey, cancellationToken)
                .ConfigureAwait(false);
            if (response.IsSuccess)
            {
                return true;
            }

            if (response.HttpStatus is 404 or 405 or 422)
            {
                continue;
            }
        }

        var legacyPath = $"api/v3/me/notifications/make-read/{Uri.EscapeDataString(type)}";
        var legacy = await _api
            .PostJsonEmptyAsync<NotificationMarkReadData>(legacyPath, idempotencyKey, cancellationToken)
            .ConfigureAwait(false);
        return legacy.IsSuccess;
    }

    private static IEnumerable<string> EnumerateChannelApiTypes(NotificationChannelDefinition channel)
    {
        yield return channel.ApiType;
        foreach (var extra in channel.SupplementalApiTypes)
        {
            if (!string.IsNullOrWhiteSpace(extra)
                && !extra.Equals(channel.ApiType, StringComparison.OrdinalIgnoreCase))
            {
                yield return extra.Trim();
            }
        }
    }

    private static List<NotificationItemDto> DeduplicateNotifications(IEnumerable<NotificationItemDto> items)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var list = new List<NotificationItemDto>();
        foreach (var item in items)
        {
            var key = item.EffectiveId;
            if (key.Length == 0)
            {
                key = $"{item.DataType}:{item.ResolvePrimaryText()}:{item.CreatedAt}";
            }

            if (!seen.Add(key))
            {
                continue;
            }

            list.Add(item);
        }

        return list;
    }

    private async Task<IReadOnlyList<NotificationItemDto>> TryParseListFromRawAsync(
        string path,
        CancellationToken cancellationToken)
    {
        var raw = await _api.GetContentAsync(path, cancellationToken).ConfigureAwait(false);
        if (!raw.IsSuccess || string.IsNullOrWhiteSpace(raw.Data))
        {
            return Array.Empty<NotificationItemDto>();
        }

        try
        {
            using var doc = JsonDocument.Parse(raw.Data);
            var root = doc.RootElement;
            if (root.TryGetProperty("data", out var data))
            {
                root = data;
            }

            if (root.TryGetProperty("list", out var listEl) && listEl.ValueKind == JsonValueKind.Array)
            {
                return DeserializeArray(listEl);
            }

            if (root.TryGetProperty("items", out var itemsEl) && itemsEl.ValueKind == JsonValueKind.Array)
            {
                return DeserializeArray(itemsEl);
            }

            if (root.ValueKind == JsonValueKind.Array)
            {
                return DeserializeArray(root);
            }
        }
        catch (JsonException)
        {
            // ignore
        }

        return Array.Empty<NotificationItemDto>();
    }

    private static List<NotificationItemDto> DeserializeArray(JsonElement array)
    {
        var list = new List<NotificationItemDto>();
        foreach (var el in array.EnumerateArray())
        {
            try
            {
                var item = JsonSerializer.Deserialize<NotificationItemDto>(el.GetRawText(), FishPiApiJson.Options);
                if (item is not null)
                {
                    item.ResolvedCommenterDisplay = NotificationItemRawParser.ResolveCommenterDisplay(el, item);
                    item.ResolvedCommenterLogin = NotificationItemRawParser.ResolveCommenterLogin(el, item);
                    list.Add(item);
                }
            }
            catch (JsonException)
            {
                // skip bad row
            }
        }

        return list;
    }

    private static bool IsNotFound<T>(FishPiApiCallResult<T> response)
        where T : class =>
        response.HttpStatus == 404 ||
        string.Equals(response.BusinessCode, "not_found", StringComparison.OrdinalIgnoreCase);
}