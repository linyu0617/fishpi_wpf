using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.Services.Chat;

public interface IFishPiRedPacketService
{
    Task<RedPacketTypesData?> GetTypesAsync(CancellationToken cancellationToken = default);

    Task<RedPacketOperationResult<RedPacketCreateData>> CreateAsync(
        RedPacketCreateRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<RedPacketOperationResult<RedPacketDetailData>> GetDetailAsync(
        string packetId,
        CancellationToken cancellationToken = default);

    Task<RedPacketOperationResult<RedPacketClaimResultData>> ClaimAsync(
        string packetId,
        bool riskAccepted,
        string idempotencyKey,
        int? gesture = null,
        CancellationToken cancellationToken = default);
}

public sealed class RedPacketOperationResult<T> where T : class
{
    public bool IsSuccess { get; init; }

    public T? Data { get; init; }

    public string? ErrorMessage { get; init; }

    public string? BusinessCode { get; init; }

    public int? HttpStatus { get; init; }

    public static RedPacketOperationResult<T> Ok(T? data) =>
        new() { IsSuccess = true, Data = data };

    public static RedPacketOperationResult<T> Fail(
        string message,
        string? businessCode = null,
        int? httpStatus = null) =>
        new() { ErrorMessage = message, BusinessCode = businessCode, HttpStatus = httpStatus };
}
