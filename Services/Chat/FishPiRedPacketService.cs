using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Services.Api;

namespace FishPi.Desktop.Services.Chat;

public sealed class FishPiRedPacketService : IFishPiRedPacketService
{
    private readonly FishPiApiClient _api;

    public FishPiRedPacketService(FishPiApiClient api) => _api = api;

    public async Task<RedPacketTypesData?> GetTypesAsync(CancellationToken cancellationToken = default)
    {
        var response = await _api
            .GetAsync<RedPacketTypesData>("api/v3/chat/red-packet-types", cancellationToken)
            .ConfigureAwait(false);
        return response.IsSuccess ? response.Data : null;
    }

    public async Task<RedPacketOperationResult<RedPacketCreateData>> CreateAsync(
        RedPacketCreateRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var error = RedPacketRules.ValidateCreate(
            request.Type,
            request.Money,
            request.Count ?? 0,
            request.RecipientIds,
            request.Message,
            request.RiskAccepted == true,
            request.Gesture);
        if (error is not null)
        {
            return RedPacketOperationResult<RedPacketCreateData>.Fail(error);
        }

        var response = await _api
            .PostJsonAsync<RedPacketCreateData>(
                "api/v3/chat/red-packets",
                request,
                idempotencyKey,
                cancellationToken)
            .ConfigureAwait(false);

        return response.IsSuccess
            ? RedPacketOperationResult<RedPacketCreateData>.Ok(response.Data)
            : RedPacketOperationResult<RedPacketCreateData>.Fail(
                response.ErrorMessage ?? "发送红包失败。",
                response.BusinessCode,
                response.HttpStatus);
    }

    public async Task<RedPacketOperationResult<RedPacketDetailData>> GetDetailAsync(
        string packetId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(packetId))
        {
            return RedPacketOperationResult<RedPacketDetailData>.Fail("红包编号无效。");
        }

        var path = $"api/v3/chat/red-packets/{Uri.EscapeDataString(packetId.Trim())}";
        var response = await _api.GetAsync<RedPacketDetailData>(path, cancellationToken).ConfigureAwait(false);
        return response.IsSuccess
            ? RedPacketOperationResult<RedPacketDetailData>.Ok(response.Data)
            : RedPacketOperationResult<RedPacketDetailData>.Fail(
                response.ErrorMessage ?? "读取红包详情失败。",
                response.BusinessCode,
                response.HttpStatus);
    }

    public async Task<RedPacketOperationResult<RedPacketClaimResultData>> ClaimAsync(
        string packetId,
        bool riskAccepted,
        string idempotencyKey,
        int? gesture = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(packetId))
        {
            return RedPacketOperationResult<RedPacketClaimResultData>.Fail("红包编号无效。");
        }

        if (gesture is not null && !RedPacketRules.IsValidGesture(gesture))
        {
            return RedPacketOperationResult<RedPacketClaimResultData>.Fail("出拳无效。");
        }

        var path = $"api/v3/chat/red-packets/{Uri.EscapeDataString(packetId.Trim())}/claims";
        object body = riskAccepted || gesture is not null
            ? new RedPacketClaimRequest
            {
                RiskAccepted = riskAccepted ? true : null,
                Gesture = gesture,
            }
            : new Dictionary<string, object>();

        var response = await _api
            .PostJsonAsync<RedPacketClaimResultData>(path, body, idempotencyKey, cancellationToken)
            .ConfigureAwait(false);

        return response.IsSuccess
            ? RedPacketOperationResult<RedPacketClaimResultData>.Ok(response.Data)
            : RedPacketOperationResult<RedPacketClaimResultData>.Fail(
                response.ErrorMessage ?? "领取红包失败。",
                response.BusinessCode,
                response.HttpStatus);
    }
}
