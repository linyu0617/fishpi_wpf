using FishPi.Desktop.Models.Emotion;

namespace FishPi.Desktop.Services.Emotion;

public interface IFishPiEmotionService
{
    Task<IReadOnlyList<string>> GetFrequentAliasesAsync(CancellationToken cancellationToken = default);

    Task<EmotionOptionsResult> GetEmotionOptionsAsync(CancellationToken cancellationToken = default);

    Task<EmojiPage<EmojiGroupDto>> GetEmojiGroupsAsync(int page = 1, int size = 50, CancellationToken cancellationToken = default);

    Task<EmojiPage<EmojiItemDto>> GetGroupEmojisAsync(
        string groupId,
        int page = 1,
        int size = 50,
        CancellationToken cancellationToken = default);
}