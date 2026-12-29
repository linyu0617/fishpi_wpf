using FishPi.Desktop.Models.Emotion;
using FishPi.Desktop.Services.Api;

namespace FishPi.Desktop.Services.Emotion;

public sealed class FishPiEmotionService : IFishPiEmotionService
{
    private const string SettingsBase = "api/v3/me/settings";

    private readonly FishPiApiClient _api;

    public FishPiEmotionService(FishPiApiClient api) => _api = api;

    public async Task<IReadOnlyList<string>> GetFrequentAliasesAsync(CancellationToken cancellationToken = default)
    {
        var result = await _api.GetAsync<FrequentEmotionsData>($"{SettingsBase}/emotions", cancellationToken)
            .ConfigureAwait(false);
        if (!result.IsSuccess || result.Data?.Emotions is null)
        {
            throw new InvalidOperationException(result.ErrorMessage ?? "读取常用表情失败。");
        }

        return result.Data.Emotions;
    }

    public async Task<EmotionOptionsResult> GetEmotionOptionsAsync(CancellationToken cancellationToken = default)
    {
        var result = await _api
            .GetAsync<EmotionOptionsData>($"{SettingsBase}/emotion-options", cancellationToken)
            .ConfigureAwait(false);
        if (!result.IsSuccess || result.Data?.Groups is null || result.Data.Defaults is null)
        {
            throw new InvalidOperationException(result.ErrorMessage ?? "读取表情目录失败。");
        }

        var groups = result.Data.Groups;
        var defaults = result.Data.Defaults;
        var catalog = new HashSet<string>(groups.SelectMany(static g => g), StringComparer.Ordinal);
        if (defaults.Any(alias => string.IsNullOrWhiteSpace(alias) || !catalog.Contains(alias)))
        {
            throw new InvalidOperationException("表情目录数据无效。");
        }

        var normalizedGroups = groups
            .Select(static list => (IReadOnlyList<string>)list.Where(static a => !string.IsNullOrWhiteSpace(a)).ToList())
            .Where(static list => list.Count > 0)
            .ToList();

        return new EmotionOptionsResult
        {
            Groups = normalizedGroups,
            Defaults = defaults.Where(static a => !string.IsNullOrWhiteSpace(a)).ToList(),
            GroupNames = result.Data.GroupNames?.Where(static n => !string.IsNullOrWhiteSpace(n)).ToList(),
        };
    }

    public async Task<EmojiPage<EmojiGroupDto>> GetEmojiGroupsAsync(
        int page = 1,
        int size = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await _api
            .GetAsync<EmojiGroupListData>($"{SettingsBase}/emoji-groups?{BuildPageQuery(page, size)}", cancellationToken)
            .ConfigureAwait(false);
        return MapPage(result.Data?.List, result.Data?.Pagination, result.ErrorMessage);
    }

    public async Task<EmojiPage<EmojiItemDto>> GetGroupEmojisAsync(
        string groupId,
        int page = 1,
        int size = 50,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(groupId))
        {
            throw new ArgumentException("分组 ID 不能为空。", nameof(groupId));
        }

        var encoded = Uri.EscapeDataString(groupId.Trim());
        var result = await _api
            .GetAsync<EmojiItemListData>(
                $"{SettingsBase}/emoji-groups/{encoded}/emojis?{BuildPageQuery(page, size)}",
                cancellationToken)
            .ConfigureAwait(false);
        return MapPage(result.Data?.List, result.Data?.Pagination, result.ErrorMessage);
    }

    private static EmojiPage<T> MapPage<T>(List<T>? list, EmojiPaginationDto? pagination, string? error)
    {
        if (list is null || pagination is null)
        {
            throw new InvalidOperationException(error ?? "表情分页数据无效。");
        }

        return new EmojiPage<T>
        {
            List = list,
            Page = pagination.P,
            PageSize = pagination.Size,
            Total = pagination.Total,
            PageCount = pagination.PageCount,
        };
    }

    private static string BuildPageQuery(int page, int size) => $"p={page}&size={size}";
}