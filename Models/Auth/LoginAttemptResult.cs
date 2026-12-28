namespace FishPi.Desktop.Models.Auth;

public sealed class LoginAttemptResult
{
    public bool IsSuccess { get; init; }

    public bool RequiresMfa { get; init; }

    public bool RequiresCaptcha { get; init; }

    public string? Message { get; init; }

    public static LoginAttemptResult Success(string? message = null) =>
        new() { IsSuccess = true, Message = message };

    public static LoginAttemptResult Failed(string message) =>
        new() { Message = message };

    public static LoginAttemptResult MfaRequired(string? message = null) =>
        new() { RequiresMfa = true, Message = message ?? "请输入两步验证码后再次登录。" };

    public static LoginAttemptResult CaptchaRequired(string? message = null) =>
        new() { RequiresCaptcha = true, Message = message ?? "需要人机验证，请先在网页完成验证后再试。" };
}