using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Helpers;

internal static class ChatMessageLayout
{
    public static string ResolveAuthorAccountKey(ChatAuthorDto? author)
    {
        if (!string.IsNullOrWhiteSpace(author?.UserName))
        {
            return author.UserName.Trim();
        }

        return ChatAuthorDisplay.ResolveName(author);
    }

    public static bool IsOutgoingMessage(ChatAuthorDto? author, IEnumerable<string?>? currentIdentityKeys)
    {
        if (currentIdentityKeys is null)
        {
            return false;
        }

        var keys = currentIdentityKeys
            .Where(static k => !string.IsNullOrWhiteSpace(k))
            .Select(static k => k!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (keys.Length == 0)
        {
            return false;
        }

        var authorUserNames = new[]
        {
            author?.UserName,
            author?.UserNickname,
            author?.Nickname,
            author?.DisplayName,
            ChatAuthorDisplay.ResolveName(author),
        };

        foreach (var key in keys)
        {
            foreach (var candidate in authorUserNames)
            {
                if (!string.IsNullOrWhiteSpace(candidate) &&
                    candidate.Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static bool CanGroupWith(ChatMessageItemViewModel previous, ChatMessageItemViewModel next) =>
        previous.IsOutgoing == next.IsOutgoing
        && string.Equals(previous.AuthorAccountKey, next.AuthorAccountKey, StringComparison.OrdinalIgnoreCase);

    public static void ApplyContinuationLayout(ChatMessageItemViewModel item, ChatMessageItemViewModel? previous)
    {
        if (item.BubbleKind == MessageBubbleKind.Feature)
        {
            if (item.IsPointLedger)
            {
                item.ShowAvatar = false;
                item.ShowAuthorHeader = false;
            }
            else
            {
                item.ShowAvatar = true;
                item.ShowAuthorHeader = true;
            }

            return;
        }

        if (previous is not null && CanGroupWith(previous, item))
        {
            item.ShowAvatar = false;
            item.ShowAuthorHeader = false;
            return;
        }

        item.ShowAvatar = true;
        item.ShowAuthorHeader = true;
    }
}