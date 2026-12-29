namespace FishPi.Desktop.Helpers;

/// <summary>
/// 输入框内「@前缀」联想上下文；@ 后可输入昵称或用户名片段用于本地模糊筛选。
/// </summary>
public readonly record struct ComposerMentionContext(int AtIndex, string Prefix)
{
    public static bool TryParse(string text, int caret, out ComposerMentionContext context)
    {
        context = default;
        if (string.IsNullOrEmpty(text) || caret < 0 || caret > text.Length)
        {
            return false;
        }

        var end = caret;
        var i = end - 1;
        while (i >= 0 && !char.IsWhiteSpace(text[i]))
        {
            if (text[i] == '@')
            {
                break;
            }

            i--;
        }

        if (i < 0 || text[i] != '@')
        {
            return false;
        }

        var atIndex = i;
        if (atIndex > 0 && !char.IsWhiteSpace(text[atIndex - 1]))
        {
            return false;
        }

        var prefix = text.Substring(atIndex + 1, end - atIndex - 1);
        context = new ComposerMentionContext(atIndex, prefix);
        return true;
    }
}