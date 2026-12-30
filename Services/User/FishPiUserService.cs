using System.Globalization;
using FishPi.Desktop.Models.Auth;
using FishPi.Desktop.Models.User;
using FishPi.Desktop.Services.Api;

namespace FishPi.Desktop.Services.User;

public sealed class FishPiUserService : IFishPiUserService
{
    private readonly FishPiApiClient _api;
    private readonly AuthSession _session;

    public FishPiUserService(FishPiApiClient api, AuthSession session)
    {
        _api = api;
        _session = session;
    }

    public async Task<UserProfileCard> LoadProfileCardAsync(CancellationToken cancellationToken = default)
    {
        var fallbackName = string.IsNullOrWhiteSpace(_session.DisplayUserName)
            ? "用户"
            : _session.DisplayUserName.Trim();

        var meTask = _api.GetAsync<MeData>("api/v3/me", cancellationToken);
        var checkinTask = _api.GetAsync<MeCheckinData>("api/v3/me/checkin", cancellationToken);
        var parkingTask = _api.GetAsync<MeParkingSnapshotData>("api/v3/me/parking", cancellationToken);

        await Task.WhenAll(meTask, checkinTask, parkingTask).ConfigureAwait(false);

        var meResult = await meTask.ConfigureAwait(false);
        var checkinResult = await checkinTask.ConfigureAwait(false);
        var parkingResult = await parkingTask.ConfigureAwait(false);

        if (!meResult.IsSuccess || meResult.Data is null)
        {
            return FallbackCard(fallbackName);
        }

        var me = meResult.Data;
        var name = string.IsNullOrWhiteSpace(me.UserNickname) ? me.UserName : me.UserNickname;
        if (string.IsNullOrWhiteSpace(name))
        {
            name = fallbackName;
        }

        _session.SetProfile(me.UserName, name);

        var userNumber = !string.IsNullOrWhiteSpace(me.UserNo)
            ? me.UserNo!
            : !string.IsNullOrWhiteSpace(me.OId)
                ? me.OId!
                : !string.IsNullOrWhiteSpace(me.Id)
                    ? me.Id!
                    : string.IsNullOrWhiteSpace(me.UserName) ? "—" : me.UserName;

        var onlineMinutes = me.OnlineMinute?.ToString("N0", CultureInfo.GetCultureInfo("zh-CN")) ?? "—";

        var todayActivity = "—";
        var checkInStatus = "—";
        if (checkinResult.IsSuccess && checkinResult.Data is not null)
        {
            var checkin = checkinResult.Data;
            todayActivity = $"{checkin.Liveness.ToString("0.##", CultureInfo.InvariantCulture)}%";
            checkInStatus = checkin.CheckedIn ? "今日已签到" : "待签到";
        }

        var points = me.UserPoint?.ToString() ?? "—";

        var parkCoins = await ResolveParkCoinsAsync(parkingResult, cancellationToken).ConfigureAwait(false);

        var userId = !string.IsNullOrWhiteSpace(me.Id)
            ? me.Id.Trim()
            : string.IsNullOrWhiteSpace(me.OId) ? null : me.OId.Trim();

        return new UserProfileCard
        {
            DisplayName = name!,
            LoginUserName = string.IsNullOrWhiteSpace(me.UserName) ? null : me.UserName.Trim(),
            UserId = userId,
            UserNumber = userNumber,
            OnlineMinutes = onlineMinutes,
            TodayActivity = todayActivity,
            CheckInStatus = checkInStatus,
            Points = points,
            ParkCoins = parkCoins,
        };
    }

    private async Task<string> ResolveParkCoinsAsync(
        FishPiApiCallResult<MeParkingSnapshotData> parkingResult,
        CancellationToken cancellationToken)
    {
        if (parkingResult.IsSuccess && parkingResult.Data is not null)
        {
            return parkingResult.Data.Coins.ToString(CultureInfo.InvariantCulture);
        }

        var petResult = await _api.GetAsync<MePetWalletData>("api/v3/me/pet", cancellationToken).ConfigureAwait(false);
        if (petResult.IsSuccess && petResult.Data?.Wallet is not null)
        {
            return petResult.Data.Wallet.Coins.ToString(CultureInfo.InvariantCulture);
        }

        return "—";
    }

    public async Task<PublicUserData?> GetPublicUserAsync(
        string userName,
        CancellationToken cancellationToken = default)
    {
        var key = userName.Trim();
        if (key.Length == 0)
        {
            return null;
        }

        var path = $"api/v3/users/{Uri.EscapeDataString(key)}";
        var result = await _api.GetAsync<PublicUserData>(path, cancellationToken).ConfigureAwait(false);
        return result.IsSuccess ? result.Data : null;
    }

    public async Task<UserProfileCard> LoadPublicProfileCardAsync(
        string userName,
        CancellationToken cancellationToken = default)
    {
        var key = userName.Trim();
        if (key.Length == 0)
        {
            return FallbackCard("—");
        }

        var path = $"api/v3/users/{Uri.EscapeDataString(key)}";
        var result = await _api.GetAsync<PublicUserData>(path, cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess || result.Data is null)
        {
            return FallbackCard(key);
        }

        var u = result.Data;
        var display = string.IsNullOrWhiteSpace(u.UserNickname) ? u.UserName : u.UserNickname;
        if (string.IsNullOrWhiteSpace(display))
        {
            display = key;
        }

        var userNumber = !string.IsNullOrWhiteSpace(u.UserNo)
            ? u.UserNo!
            : !string.IsNullOrWhiteSpace(u.OId)
                ? u.OId!
                : !string.IsNullOrWhiteSpace(u.Id)
                    ? u.Id!
                    : string.IsNullOrWhiteSpace(u.UserName) ? key : u.UserName!;

        var onlineMinutes = u.OnlineMinute?.ToString("N0", CultureInfo.GetCultureInfo("zh-CN")) ?? "—";
        var points = u.UserPoint?.ToString() ?? "—";

        string? social = null;
        if (u.FollowerCount is not null || u.FollowingUserCount is not null)
        {
            var followers = u.FollowerCount?.ToString(CultureInfo.InvariantCulture) ?? "—";
            var following = u.FollowingUserCount?.ToString(CultureInfo.InvariantCulture) ?? "—";
            social = $"粉丝 {followers} · 关注 {following}";
        }

        var onlineHint = u.UserOnlineFlag == true ? "当前在线" : null;

        var userId = !string.IsNullOrWhiteSpace(u.OId)
            ? u.OId.Trim()
            : string.IsNullOrWhiteSpace(u.Id) ? null : u.Id.Trim();

        return new UserProfileCard
        {
            DisplayName = display.Trim(),
            LoginUserName = string.IsNullOrWhiteSpace(u.UserName) ? key : u.UserName.Trim(),
            UserId = userId,
            UserIntro = string.IsNullOrWhiteSpace(u.UserIntro) ? onlineHint : u.UserIntro.Trim(),
            SocialSummary = social,
            UserNumber = userNumber,
            OnlineMinutes = onlineMinutes,
            TodayActivity = onlineHint ?? "—",
            CheckInStatus = string.IsNullOrWhiteSpace(u.UserRole) ? "—" : u.UserRole.Trim(),
            Points = points,
            ParkCoins = "—",
        };
    }

    private static UserProfileCard FallbackCard(string fallbackName) =>
        new()
        {
            DisplayName = fallbackName,
            UserNumber = "—",
            OnlineMinutes = "—",
            TodayActivity = "—",
            CheckInStatus = "—",
            Points = "—",
            ParkCoins = "—",
        };
}