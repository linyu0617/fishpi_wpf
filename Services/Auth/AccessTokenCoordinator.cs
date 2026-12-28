using FishPi.Desktop.Models.Auth;

namespace FishPi.Desktop.Services.Auth;

/// <summary>
/// 在访问令牌过期前自动调用 refresh，并避免并发刷新。
/// </summary>
public sealed class AccessTokenCoordinator : IAsyncDisposable
{
    private static readonly TimeSpan RefreshLeadTime = TimeSpan.FromSeconds(120);
    private static readonly TimeSpan BackgroundInterval = TimeSpan.FromSeconds(30);

    private readonly IFishPiAuthService _authService;
    private readonly AuthSession _session;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private CancellationTokenSource? _backgroundCts;

    public AccessTokenCoordinator(IFishPiAuthService authService, AuthSession session)
    {
        _authService = authService;
        _session = session;
    }

    public void StartBackgroundRefresh()
    {
        StopBackgroundRefresh();
        _backgroundCts = new CancellationTokenSource();
        _ = RunBackgroundRefreshAsync(_backgroundCts.Token);
    }

    public void StopBackgroundRefresh()
    {
        _backgroundCts?.Cancel();
        _backgroundCts?.Dispose();
        _backgroundCts = null;
    }

    public async Task<bool> EnsureValidAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        if (!_session.ShouldRefresh(RefreshLeadTime))
        {
            return _session.IsAuthenticated;
        }

        await _refreshLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_session.ShouldRefresh(RefreshLeadTime))
            {
                return _session.IsAuthenticated;
            }

            return await _authService.RefreshAccessTokenAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private async Task RunBackgroundRefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timer = new PeriodicTimer(BackgroundInterval);
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                await EnsureValidAccessTokenAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // 正常停止。
        }
    }

    public ValueTask DisposeAsync()
    {
        StopBackgroundRefresh();
        _refreshLock.Dispose();
        return ValueTask.CompletedTask;
    }
}