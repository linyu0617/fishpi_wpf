using System.Globalization;
using System.Text.Json;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Models.Messages;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Helpers;

public static class PrivateMessagePresentation
{
    public static ChatMessageDto ToChatMessageDto(
        PrivateMessageDto message,
        ChatUserBriefDto? peerProfile,
        IEnumerable<string?>? currentIdentityKeys,
        string? currentUserId)
    {
        var author = ResolveAuthor(message, peerProfile, currentIdentityKeys, currentUserId);
        var contentText = ResolveMarkdown(message);
        JsonElement contentElement = default;
        if (!string.IsNullOrEmpty(contentText))
        {
            contentElement = JsonSerializer.SerializeToElement(contentText);
        }

        return new ChatMessageDto
        {
            Id = message.Id,
            CreatedAt = ResolveCreatedAtUnix(message),
            Type = "text",
            Content = contentElement,
            ContentHtml = message.ContentHtml,
            Author = author,
        };
    }

    public static ChatMessageItemViewModel ToItemViewModel(
        PrivateMessageDto message,
        ChatUserBriefDto? peerProfile,
        IEnumerable<string?>? currentIdentityKeys,
        string? currentUserId,
        string? peerId = null)
    {
        var peerKey = peerId ?? peerProfile?.Id;
        var isOutgoing = PrivateMessageText.IsFromSelf(message, currentUserId, peerKey, currentIdentityKeys);
        return ChatMessagePresentation.FromDto(
            ToChatMessageDto(message, peerProfile, currentIdentityKeys, currentUserId),
            currentIdentityKeys,
            isOutgoing);
    }

    public static string? ResolveConversationPreview(
        PrivateConversationDto conversation,
        string? currentUserId,
        IEnumerable<string?>? currentIdentityKeys)
    {
        var latest = conversation.EffectiveLatest;
        var text = PrivateMessageText.ResolvePreview(latest) ?? conversation.FallbackPreviewText;
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        text = text.Trim();
        var peerId = conversation.EffectivePeerId;
        if (latest is not null &&
            PrivateMessageText.IsFromSelf(latest, currentUserId, peerId, currentIdentityKeys))
        {
            return $"我：{text}";
        }

        return text;
    }

    public static string ResolvePeerTitle(PrivateConversationDto conversation)
    {
        var peer = conversation.EffectivePeer;
        if (peer is not null)
        {
            if (!string.IsNullOrWhiteSpace(peer.UserNickname))
            {
                return peer.UserNickname.Trim();
            }

            if (!string.IsNullOrWhiteSpace(peer.UserName))
            {
                return peer.UserName.Trim();
            }
        }

        var id = conversation.EffectivePeerId;
        return string.IsNullOrWhiteSpace(id) ? "私信" : $"用户 {id}";
    }

    private static ChatAuthorDto? ResolveAuthor(
        PrivateMessageDto message,
        ChatUserBriefDto? peerProfile,
        IEnumerable<string?>? currentIdentityKeys,
        string? currentUserId)
    {
        var peerKey = peerProfile?.Id;
        if (PrivateMessageText.IsFromSelf(message, currentUserId, peerKey, currentIdentityKeys))
        {
            if (message.Sender is not null)
            {
                return message.Sender;
            }

            if (message.Author is not null)
            {
                return message.Author;
            }

            var selfName = currentIdentityKeys?
                .FirstOrDefault(k => !string.IsNullOrWhiteSpace(k));
            return new ChatAuthorDto { UserName = selfName?.Trim() };
        }

        if (message.Sender is not null)
        {
            return message.Sender;
        }

        if (message.Author is not null)
        {
            return message.Author;
        }

        if (peerProfile is null)
        {
            return null;
        }

        return new ChatAuthorDto
        {
            UserName = peerProfile.UserName,
            UserNickname = peerProfile.UserNickname,
        };
    }

    private static long ResolveCreatedAtUnix(PrivateMessageDto message)
    {
        if (message.CreatedAt > 0)
        {
            return message.CreatedAt;
        }

        var fromSentAt = SessionListTimeFormat.FromApiSentAt(message.SentAt);
        return fromSentAt?.ToUnixTimeMilliseconds() ?? 0;
    }

    private static string? ResolveMarkdown(PrivateMessageDto message) => PrivateMessageText.ResolveMarkdown(message);
}