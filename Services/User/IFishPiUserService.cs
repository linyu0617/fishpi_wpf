using FishPi.Desktop.Models.User;

namespace FishPi.Desktop.Services.User;

public interface IFishPiUserService
{
    Task<UserProfileCard> LoadProfileCardAsync(CancellationToken cancellationToken = default);

    Task<UserProfileCard> LoadPublicProfileCardAsync(string userName, CancellationToken cancellationToken = default);

    Task<PublicUserData?> GetPublicUserAsync(string userName, CancellationToken cancellationToken = default);
}