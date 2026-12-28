using FishPi.Desktop.Models.Auth;

namespace FishPi.Desktop.Services.Auth;

public interface IFishPiAuthService
{
    bool IsAuthenticated { get; }

    Task<LoginAttemptResult> LoginAsync(
        string nameOrEmail,
        string password,
        string? mfaCode = null,
        CancellationToken cancellationToken = default);

    Task<LoginAttemptResult> TryRestoreSessionAsync(CancellationToken cancellationToken = default);

    Task<bool> RefreshAccessTokenAsync(CancellationToken cancellationToken = default);

    Task LogoutAsync(CancellationToken cancellationToken = default);
}