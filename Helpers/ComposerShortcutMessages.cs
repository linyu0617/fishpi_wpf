namespace FishPi.Desktop.Helpers;

public static class ComposerShortcutMessages
{
    /// <summary>
    /// 根据快捷功能 id 生成要发到聊天室的话术；未知 id 返回 null。
    /// </summary>
    public static string? Format(string featureId) =>
        featureId switch
        {
            "rob" => "冰冰 去打劫",
            "red-packet" => $"冰冰 来个红包{Random.Shared.Next(0, 51)}",
            "daily-beg" => "鸽 行行好吧",
            "backpack" => "鸽 查看背包",
            _ => null,
        };
}