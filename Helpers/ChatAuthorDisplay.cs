using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.Helpers;

internal static class ChatAuthorDisplay
{
    public static string ResolveName(ChatAuthorDto? author)
    {
        foreach (var candidate in new[]
                 {
                     author?.UserNickname,
                     author?.Nickname,
                     author?.DisplayName,
                     author?.UserName,
                 })
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate.Trim();
            }
        }

        return "系统";
    }

    public static string? ResolveNameOrNull(ChatAuthorDto? author)
    {
        foreach (var candidate in new[]
                 {
                     author?.UserNickname,
                     author?.Nickname,
                     author?.DisplayName,
                     author?.UserName,
                 })
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate.Trim();
            }
        }

        return null;
    }
}