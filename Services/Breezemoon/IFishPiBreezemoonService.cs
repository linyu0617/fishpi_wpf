using FishPi.Desktop.Models.Breezemoon;

namespace FishPi.Desktop.Services.Breezemoon;

public interface IFishPiBreezemoonService
{
    Task<BreezemoonListResult> GetListAsync(
        int page = 1,
        int size = 10,
        CancellationToken cancellationToken = default);

    Task<BreezemoonPublishResult> PublishAsync(
        string content,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}
