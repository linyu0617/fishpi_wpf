using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Services.Auth;
using FishPi.Desktop.Services.Http;

namespace FishPi.Desktop.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly IFishPiAuthService _authService;
    private readonly CookieSessionStore _cookieStore;
    private Func<string>? _getPassword;
    private bool _hasPassword;

    public LoginViewModel(IFishPiAuthService authService, CookieSessionStore cookieStore)
    {
        _authService = authService;
        _cookieStore = cookieStore;
        UserName = _cookieStore.LoadRememberedUserName() ?? string.Empty;
        InitialPassword = _cookieStore.LoadRememberedPassword();
        AutoLogin = !string.IsNullOrEmpty(InitialPassword) || !string.IsNullOrWhiteSpace(UserName);
        IsEditingUserName = string.IsNullOrWhiteSpace(UserName);
    }

    public string? InitialPassword { get; }

    public event Action<bool>? CloseRequested;

    [ObservableProperty]
    private bool _isAccountLoginSelected = true;

    [ObservableProperty]
    private string _userName = string.Empty;

    [ObservableProperty]
    private string _mfaCode = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isMfaVisible;

    [ObservableProperty]
    private bool _autoLogin;

    [ObservableProperty]
    private bool _isEditingUserName;

    [ObservableProperty]
    private bool _isPasswordVisible;

    public string GreetingText
    {
        get
        {
            var displayName = NavProfileDisplay.ResolveLocalDisplayName(_cookieStore, UserName);
            if (string.IsNullOrWhiteSpace(displayName))
            {
                return "你好，欢迎登录";
            }

            return $"你好，{GetFriendlyDisplayName(displayName)}";
        }
    }

    public string AvatarInitial =>
        NavProfileDisplay.GetAvatarInitial(NavProfileDisplay.ResolveLocalDisplayName(_cookieStore, UserName));

    public bool ShowCompactAccount =>
        !IsEditingUserName && !string.IsNullOrWhiteSpace(UserName);

    public bool ShowAccountEditor => !ShowCompactAccount;

    public void SetPasswordProvider(Func<string> getPassword) => _getPassword = getPassword;

    public void NotifyPasswordChanged(string password)
    {
        var has = !string.IsNullOrEmpty(password);
        if (_hasPassword == has)
        {
            return;
        }

        _hasPassword = has;
        LoginCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void SelectAccountLogin() => IsAccountLoginSelected = true;

    [RelayCommand]
    private void SelectScanLogin() => IsAccountLoginSelected = false;

    [RelayCommand]
    private void BeginEditAccount() => IsEditingUserName = true;

    [RelayCommand]
    private void TogglePasswordVisible() => IsPasswordVisible = !IsPasswordVisible;

    [RelayCommand]
    private async Task InitializeAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = "正在检查已保存的登录…";
        try
        {
            var restored = await _authService.TryRestoreSessionAsync().ConfigureAwait(true);
            if (restored.IsSuccess)
            {
                CloseRequested?.Invoke(true);
                return;
            }

            StatusMessage = string.Empty;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync()
    {
        var password = _getPassword?.Invoke() ?? string.Empty;

        IsBusy = true;
        StatusMessage = "正在登录…";

        try
        {
            var result = await _authService
                .LoginAsync(UserName, password, string.IsNullOrWhiteSpace(MfaCode) ? null : MfaCode.Trim())
                .ConfigureAwait(true);

            if (result.RequiresMfa)
            {
                IsMfaVisible = true;
                StatusMessage = result.Message ?? "需要两步验证。";
                return;
            }

            if (result.RequiresCaptcha)
            {
                StatusMessage = result.Message ?? "需要人机验证。";
                return;
            }

            if (result.IsSuccess)
            {
                if (AutoLogin)
                {
                    _cookieStore.SaveRememberedCredentials(UserName.Trim(), password);
                }
                else
                {
                    _cookieStore.ClearRememberedCredentials();
                }

                CloseRequested?.Invoke(true);
                return;
            }

            StatusMessage = result.Message ?? "登录失败。";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanLogin() =>
        IsAccountLoginSelected
        && !IsBusy
        && !string.IsNullOrWhiteSpace(UserName)
        && _hasPassword;

    partial void OnIsBusyChanged(bool value) => LoginCommand.NotifyCanExecuteChanged();

    partial void OnUserNameChanged(string value)
    {
        LoginCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(GreetingText));
        OnPropertyChanged(nameof(AvatarInitial));
        OnPropertyChanged(nameof(ShowCompactAccount));
        OnPropertyChanged(nameof(ShowAccountEditor));
    }

    partial void OnIsEditingUserNameChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowCompactAccount));
        OnPropertyChanged(nameof(ShowAccountEditor));
    }

    partial void OnIsAccountLoginSelectedChanged(bool value) => LoginCommand.NotifyCanExecuteChanged();

    private static string GetFriendlyDisplayName(string userName)
    {
        var trimmed = userName.Trim();
        var at = trimmed.IndexOf('@');
        if (at > 0)
        {
            return trimmed[..at];
        }

        if (trimmed.Length > 11 && trimmed.All(char.IsDigit))
        {
            return trimmed[..3] + "****" + trimmed[^4..];
        }

        return trimmed.Length > 12 ? trimmed[..12] + "…" : trimmed;
    }
}