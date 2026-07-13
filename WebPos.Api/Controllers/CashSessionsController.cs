using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager,Cashier")]
[Route("api/cash-sessions")]
public sealed class CashSessionsController(CashSessionService cashSessionService, IdempotencyService idempotencyService) : ControllerBase
{
    [HttpGet("registers")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CashRegisterDto>>>> Registers(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<CashRegisterDto>>.Ok(await cashSessionService.GetRegistersAsync(cancellationToken)));
    }

    [HttpGet("active")]
    public async Task<ActionResult<ApiResponse<CashSessionDto?>>> Active(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<CashSessionDto?>.Ok(await cashSessionService.GetActiveAsync(cancellationToken)));
    }

    [HttpPost("open")]
    public async Task<ActionResult<ApiResponse<CashSessionDto>>> Open(OpenCashSessionRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<CashSessionDto>.Ok(await cashSessionService.OpenAsync(request, cancellationToken), "Kasa vardiyası açıldı."));
    }

    [HttpPost("close")]
    public async Task<ActionResult<ApiResponse<CashSessionDto>>> Close(CloseCashSessionRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        var result = await idempotencyService.ExecuteAsync("CashSession.Close", idempotencyKey, () => cashSessionService.CloseAsync(request, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<CashSessionDto>.Ok(result, "Kasa vardiyası kapatıldı."));
    }

    [HttpPost("cash-in")]
    public async Task<ActionResult<ApiResponse<CashSessionDto>>> CashIn(CashMovementRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        var result = await idempotencyService.ExecuteAsync("CashSession.CashIn", idempotencyKey, () => cashSessionService.CashInAsync(request, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<CashSessionDto>.Ok(result, "Nakit giriş kaydedildi."));
    }

    [HttpPost("cash-out")]
    public async Task<ActionResult<ApiResponse<CashSessionDto>>> CashOut(CashMovementRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        var result = await idempotencyService.ExecuteAsync("CashSession.CashOut", idempotencyKey, () => cashSessionService.CashOutAsync(request, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<CashSessionDto>.Ok(result, "Nakit çıkış kaydedildi."));
    }
}
