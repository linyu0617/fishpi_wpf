using FishPi.Desktop.Models.Messages;

namespace FishPi.Desktop.Helpers;

internal static class PrivateMessageText
{
    public static string? ResolvePreview(PrivateMessageDto? message)
    {
        if (message is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(message.Summary))
        {
            return message.Summary.Trim();
        }

        if (!string.IsNullOrWhiteSpace(message.Preview))
        {
            return message.Preview.Trim();
        }

        if (!string.IsNullOrWhiteSpace(message.ContentText))
        {
            return message.ContentText.Trim();
        }

        var markdown = ResolveMarkdown(message);
        if (!string.IsNullOrWhiteSpace(markdown))
        {
            return markdown;
        }

        return null;
    }

    public static string? ResolveMarkdown(PrivateMessageDto? message)
    {
        if (message is null)
        {
            return null;
        }

        foreach (var candidate in new[] { message.Markdown, message.Md, message.Content })
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return ChatMessageContentReader.NormalizeBody(candidate);
            }
        }

        if (!string.IsNullOrWhiteSpace(message.ContentHtml))
        {
            return ChatMessageContentReader.ToDisplayMarkdown(message.ContentHtml);
        }

        return null;
    }

    public static bool IsFromSelf(
        PrivateMessageDto message,
        string? currentUserId,
        string? peerId,
        IEnumerable<string?>? currentIdentityKeys)
    {
        if (message.FromSelf || message.FromMe || message.Self)
        {
            return true;
        }

        var senderId = ResolveSenderId(message);
        if (!string.IsNullOrWhiteSpace(currentUserId) &&
            !string.IsNullOrWhiteSpace(senderId) &&
            string.Equals(senderId.Trim(), currentUserId.Trim(), StringComparison.Ordinal))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(peerId) &&
            !string.IsNullOrWhiteSpace(senderId) &&
            string.Equals(senderId.Trim(), peerId.Trim(), StringComparison.Ordinal))
        {
            return false;
        }

        return ChatMessageLayout.IsOutgoingMessage(message.Sender ?? message.Author, currentIdentityKeys);
    }

    public static string? ResolveSenderId(PrivateMessageDto message)
    {
        if (!string.IsNullOrWhiteSpace(message.SenderId))
        {
            return message.SenderId.Trim();
        }

        var author = message.Sender ?? message.Author;
        if (!string.IsNullOrWhiteSpace(author?.Id))
        {
            return author.Id.Trim();
        }

        return string.IsNullOrWhiteSpace(author?.OId) ? null : author.OId.Trim();
    }
}