using FishPi.Desktop.Models.Breezemoon;
using FishPi.Desktop.Services.Api;

namespace FishPi.Desktop.Services.Breezemoon;

public sealed class FishPiBreezemoonService : IFishPiBreezemoonService
{
    public const int DefaultPageSize = 10;

    private readonly FishPiApiClient _api;

    public FishPiBreezemoonService(FishPiApiClient api) => _api = api;

    public async Task<BreezemoonListResult> GetListAsync(
        int page = 1,
        int size = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(page, 1);
        var safeSize = Math.Clamp(size, 1, 50);
        var path = $"api/v3/breezemoons?p={safePage}&size={safeSize}";
        var response = await _api.GetAsync<BreezemoonListData>(path, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccess)
        {
            return BreezemoonListResult.Fail(response.ErrorMessage ?? "读取清风明月失败。");
        }

        var data = response.Data;
        var items = data?.EffectiveList ?? Array.Empty<BreezemoonDto>();
        var pageCount = data?.Pagination?.EffectivePageCount ?? 0;
        var hasMore = data?.HasMore
            ?? (pageCount > 0 ? safePage < pageCount : items.Count >= safeSize);
        return BreezemoonListResult.Ok(items, safePage, pageCount, hasMore);
    }

    public async Task<BreezemoonPublishResult> PublishAsync(
        string content,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var text = content.Trim();
        if (text.Length == 0)
        {
            return BreezemoonPublishResult.Fail("清风明月内容不能为空。");
        }

        if (text.Length > 512)
        {
            return BreezemoonPublishResult.Fail("清风明月最多 512 个字符。");
        }

        var body = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["content"] = text,
        };
        var response = await _api
            .PostJsonAsync<BreezemoonDto>("api/v3/breezemoons", body, idempotencyKey, cancellationToken)
            .ConfigureAwait(false);
        if (!response.IsSuccess)
        {
            return BreezemoonPublishResult.Fail(response.ErrorMessage ?? "发布清风明月失败。");
        }

        return BreezemoonPublishResult.Ok();
    }
}
