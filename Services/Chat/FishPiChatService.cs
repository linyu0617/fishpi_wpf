using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Services.Api;

namespace FishPi.Desktop.Services.Chat;

public sealed class FishPiChatService : IFishPiChatService
{
    private readonly FishPiApiClient _api;

    public FishPiChatService(FishPiApiClient api) => _api = api;

    public async Task<ChatRoomSnapshot> LoadRoomSnapshotAsync(
        int messageSize = 30,
        CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();

        string? topicText = null;
        var topic = await _api.GetAsync<ChatTopicData>("api/v3/chat/topic", cancellationToken).ConfigureAwait(false);
        if (topic.IsSuccess)
        {
            topicText = topic.Data?.Text;
        }
        else if (!string.IsNullOrWhiteSpace(topic.ErrorMessage))
        {
            errors.Add($"话题：{topic.ErrorMessage}");
        }

        var size = Math.Clamp(messageSize, 1, 50);
        var messagesPath = $"api/v3/chat/messages?size={size}";
        var messages = await _api.GetAsync<ChatMessagesData>(messagesPath, cancellationToken).ConfigureAwait(false);

        IReadOnlyList<ChatMessageDto> list = Array.Empty<ChatMessageDto>();
        var hasMore = false;
        if (messages.IsSuccess)
        {
            list = messages.Data?.EffectiveMessages ?? Array.Empty<ChatMessageDto>();
            hasMore = messages.Data?.HasMore ?? false;
            if (list.Count == 0)
            {
                var raw = await _api.GetContentAsync(messagesPath, cancellationToken).ConfigureAwait(false);
                if (raw.IsSuccess && !string.IsNullOrWhiteSpace(raw.Data))
                {
                    var fallback = ChatMessagesJsonParser.TryParseListFromEnvelope(raw.Data);
                    if (fallback.Count > 0)
                    {
                        list = fallback;
                    }
                }
            }
        }
        else if (!string.IsNullOrWhiteSpace(messages.ErrorMessage))
        {
            errors.Add($"消息：{messages.ErrorMessage}");
            var raw = await _api.GetContentAsync(messagesPath, cancellationToken).ConfigureAwait(false);
            if (raw.IsSuccess && !string.IsNullOrWhiteSpace(raw.Data))
            {
                var fallback = ChatMessagesJsonParser.TryParseListFromEnvelope(raw.Data);
                if (fallback.Count > 0)
                {
                    list = fallback;
                    errors.RemoveAt(errors.Count - 1);
                }
            }
        }

        var onlineTotal = 0;
        var online = await _api
            .GetAsync<ChatOnlineUsersData>("api/v3/chat/online-users?p=1&size=1", cancellationToken)
            .ConfigureAwait(false);
        if (online.IsSuccess)
        {
            onlineTotal = online.Data?.Pagination?.Total ?? online.Data?.List?.Count ?? 0;
        }
        else if (!string.IsNullOrWhiteSpace(online.ErrorMessage))
        {
            errors.Add($"在线：{online.ErrorMessage}");
        }

        return new ChatRoomSnapshot
        {
            TopicText = topicText,
            OnlineVisibleTotal = onlineTotal,
            Messages = list,
            HasMoreMessages = hasMore,
            LoadError = errors.Count == 0 ? null : string.Join(Environment.NewLine, errors)
        };
    }

    public async Task<ChatMessagesFetchResult> GetMessagesAsync(
        int size = 50,
        string? afterMessageId = null,
        CancellationToken cancellationToken = default)
    {
        var clamped = Math.Clamp(size, 1, 50);
        var path = string.IsNullOrWhiteSpace(afterMessageId)
            ? $"api/v3/chat/messages?size={clamped}"
            : $"api/v3/chat/messages?size={clamped}&after={Uri.EscapeDataString(afterMessageId)}";

        var response = await _api.GetAsync<ChatMessagesData>(path, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccess)
        {
            var fallbackList = Array.Empty<ChatMessageDto>();
            var raw = await _api.GetContentAsync(path, cancellationToken).ConfigureAwait(false);
            if (raw.IsSuccess && !string.IsNullOrWhiteSpace(raw.Data))
            {
                fallbackList = ChatMessagesJsonParser.TryParseListFromEnvelope(raw.Data).ToArray();
            }

            if (fallbackList.Length > 0)
            {
                return new ChatMessagesFetchResult
                {
                    IsSuccess = true,
                    Messages = fallbackList,
                    HasMore = false,
                };
            }

            return new ChatMessagesFetchResult
            {
                ErrorMessage = response.ErrorMessage ?? "读取消息失败。",
            };
        }

        var list = response.Data?.EffectiveMessages ?? Array.Empty<ChatMessageDto>();
        if (list.Count == 0)
        {
            var raw = await _api.GetContentAsync(path, cancellationToken).ConfigureAwait(false);
            if (raw.IsSuccess && !string.IsNullOrWhiteSpace(raw.Data))
            {
                var fallback = ChatMessagesJsonParser.TryParseListFromEnvelope(raw.Data);
                if (fallback.Count > 0)
                {
                    list = fallback;
                }
            }
        }

        return new ChatMessagesFetchResult
        {
            IsSuccess = true,
            Messages = list,
            HasMore = response.Data?.HasMore ?? false,
        };
    }

    public async Task<ChatSendResult> SendMessageAsync(
        string content,
        string idempotencyKey,
        CancellationToken cancellationToken = default,
        string? replyToMessageId = null)
    {
        var text = content.Trim();
        var replyId = string.IsNullOrWhiteSpace(replyToMessageId) ? null : replyToMessageId.Trim();
        if (text.Length == 0)
        {
            return ChatSendResult.Fail("消息不能为空。");
        }

        if (text.Length > 4096)
        {
            return ChatSendResult.Fail("消息过长（最多 4096 字符）。");
        }

        if (replyId is not null && (replyId.Length > 32 || !replyId.All(char.IsDigit)))
        {
            return ChatSendResult.Fail("引用消息编号不合法。");
        }

        var body = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["content"] = text,
            ["client"] = "FishPi.Desktop/0.1"
        };
        if (replyId is not null)
        {
            body["replyToMessageId"] = replyId;
        }

        var response = await _api
            .PostJsonAsync<ChatSendData>("api/v3/chat/messages", body, idempotencyKey, cancellationToken)
            .ConfigureAwait(false);

        if (response.IsSuccess)
        {
            return ChatSendResult.Ok(response.Data?.Id);
        }

        if (response.BusinessCode == "confirmation_required")
        {
            return ChatSendResult.NeedConfirmation(response.ErrorMessage ?? "需要再次确认，请再次点击发送。");
        }

        return ChatSendResult.Fail(response.ErrorMessage ?? "发送失败。");
    }

    public async Task<IReadOnlyList<ChatUserBriefDto>> GetOnlineUsersAsync(
        CancellationToken cancellationToken = default)
    {
        const int pageSize = 50;
        var merged = new Dictionary<string, ChatUserBriefDto>(StringComparer.Ordinal);

        for (var page = 1; page <= 64; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = $"api/v3/chat/online-users?p={page}&size={pageSize}";
            var response = await _api.GetAsync<ChatOnlineUsersData>(path, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccess)
            {
                if (merged.Count > 0)
                {
                    break;
                }

                throw new InvalidOperationException(response.ErrorMessage ?? "读取在线成员失败。");
            }

            var data = response.Data;
            var list = data?.EffectiveUsers;
            if (list is null || list.Count == 0)
            {
                break;
            }

            foreach (var row in list)
            {
                var name = row.UserName?.Trim();
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }

                var key = string.IsNullOrWhiteSpace(row.Id) ? name : row.Id;
                merged[key] = row;
            }

            var pagination = data?.Pagination;
            var pageCount = pagination?.PageCount ?? 0;
            var hasMore = data?.HasMore ?? (pageCount > 0 && page < pageCount);
            if (!hasMore)
            {
                break;
            }
        }

        return merged.Values
            .OrderBy(static u => u.UserName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<ChatTopicUpdateResult> UpdateTopicAsync(
        string topicText,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var text = topicText.Trim();
        if (text.Length == 0)
        {
            return ChatTopicUpdateResult.Fail("话题不能为空。");
        }

        if (text.Length > 64)
        {
            return ChatTopicUpdateResult.Fail("话题最多 64 个字符。");
        }

        var body = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["text"] = text,
        };
        var response = await _api
            .PutJsonAsync<ChatTopicData>("api/v3/chat/topic", body, idempotencyKey, cancellationToken)
            .ConfigureAwait(false);
        if (!response.IsSuccess)
        {
            return ChatTopicUpdateResult.Fail(response.ErrorMessage ?? "修改话题失败。");
        }

        return ChatTopicUpdateResult.Ok(response.Data?.Text ?? text, response.Data?.Cost);
    }
}