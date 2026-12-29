using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Models.Messages;
using FishPi.Desktop.Services.Api;

namespace FishPi.Desktop.Services.Messages;

public sealed class FishPiPrivateMessageService : IFishPiPrivateMessageService
{
    private readonly FishPiApiClient _api;

    public FishPiPrivateMessageService(FishPiApiClient api) => _api = api;

    public async Task<ConversationsFetchResult> GetConversationsAsync(
        int page = 1,
        int size = 50,
        CancellationToken cancellationToken = default)
    {
        var clampedSize = Math.Clamp(size, 1, 50);
        var clampedPage = Math.Max(1, page);
        var path = $"api/v3/me/conversations?p={clampedPage}&size={clampedSize}";
        var response = await _api.GetAsync<PrivateConversationsData>(path, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccess)
        {
            return ConversationsFetchResult.Fail(response.ErrorMessage ?? "读取私信会话失败。");
        }

        var list = response.Data?.List ?? new List<PrivateConversationDto>();
        return ConversationsFetchResult.Ok(list);
    }

    public async Task<PrivateConversationDto?> GetConversationAsync(
        string peerId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(peerId))
        {
            return null;
        }

        var encodedPeer = Uri.EscapeDataString(peerId.Trim());
        var response = await _api
            .GetAsync<PrivateConversationDto>($"api/v3/me/conversations/{encodedPeer}", cancellationToken)
            .ConfigureAwait(false);

        return response.IsSuccess ? response.Data : null;
    }

    public async Task<PrivateMessagesFetchResult> GetMessagesAsync(
        string peerId,
        int size = 40,
        string? beforeMessageId = null,
        string? afterMessageId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(peerId))
        {
            return PrivateMessagesFetchResult.Fail("会话对方无效。");
        }

        if (!string.IsNullOrWhiteSpace(beforeMessageId) && !string.IsNullOrWhiteSpace(afterMessageId))
        {
            return PrivateMessagesFetchResult.Fail("before 与 after 不能同时使用。");
        }

        var clamped = Math.Clamp(size, 1, 50);
        var encodedPeer = Uri.EscapeDataString(peerId.Trim());
        var path = $"api/v3/me/conversations/{encodedPeer}/messages?size={clamped}";
        if (!string.IsNullOrWhiteSpace(beforeMessageId))
        {
            path += $"&before={Uri.EscapeDataString(beforeMessageId.Trim())}";
        }
        else if (!string.IsNullOrWhiteSpace(afterMessageId))
        {
            path += $"&after={Uri.EscapeDataString(afterMessageId.Trim())}";
        }

        var response = await _api.GetAsync<PrivateMessagesData>(path, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccess)
        {
            if (IsDmResourceNotFound(response))
            {
                return PrivateMessagesFetchResult.Ok(Array.Empty<PrivateMessageDto>(), false);
            }

            return PrivateMessagesFetchResult.Fail(response.ErrorMessage ?? "读取私信历史失败。");
        }

        var messages = response.Data?.EffectiveMessages ?? Array.Empty<PrivateMessageDto>();
        return PrivateMessagesFetchResult.Ok(messages, response.Data?.HasMore ?? false);
    }

    public async Task<ChatSendResult> SendMessageAsync(
        string peerId,
        string content,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var text = content.Trim();
        if (text.Length == 0)
        {
            return ChatSendResult.Fail("消息不能为空。");
        }

        if (text.Length > 10240)
        {
            return ChatSendResult.Fail("消息过长（最多 10240 字符）。");
        }

        if (string.IsNullOrWhiteSpace(peerId))
        {
            return ChatSendResult.Fail("会话对方无效。");
        }

        var resolvedPeer = peerId.Trim();
        var body = new PrivateMessageSendRequest(text);

        var encodedPeer = Uri.EscapeDataString(resolvedPeer);
        var response = await _api
            .PostJsonAsync<PrivateMessageSendData>(
                $"api/v3/me/conversations/{encodedPeer}/messages",
                body,
                idempotencyKey,
                cancellationToken)
            .ConfigureAwait(false);

        if (response.IsSuccess)
        {
            return ChatSendResult.Ok(response.Data?.Id);
        }

        return ChatSendResult.Fail(response.ErrorMessage ?? "发送失败。");
    }

    public async Task<bool> MarkConversationReadAsync(
        string peerId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(peerId))
        {
            return false;
        }

        var encodedPeer = Uri.EscapeDataString(peerId.Trim());
        var response = await _api
            .PostJsonEmptyAsync<PrivateConversationReadData>(
                $"api/v3/me/conversations/{encodedPeer}/read",
                idempotencyKey,
                cancellationToken)
            .ConfigureAwait(false);

        return response.IsSuccess;
    }

    public async Task<int?> GetUnreadCountAsync(CancellationToken cancellationToken = default)
    {
        var response = await _api
            .GetAsync<PrivateUnreadCountData>("api/v3/me/messages/unread-count", cancellationToken)
            .ConfigureAwait(false);

        if (!response.IsSuccess)
        {
            return null;
        }

        return response.Data?.EffectiveCount ?? 0;
    }

    private static bool IsDmResourceNotFound<T>(FishPiApiCallResult<T> response)
        where T : class
    {
        if (response.IsSuccess)
        {
            return false;
        }

        if (response.HttpStatus == 404)
        {
            return true;
        }

        return string.Equals(response.BusinessCode, "not_found", StringComparison.OrdinalIgnoreCase);
    }
}