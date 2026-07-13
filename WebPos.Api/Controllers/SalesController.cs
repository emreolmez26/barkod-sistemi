using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager,Cashier")]
[Route("api/[controller]")]
public sealed class SalesController(SaleService saleService, RefundService refundService, IdempotencyService idempotencyService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SaleDto>>>> Get([FromQuery] SaleQuery query, CancellationToken cancellationToken)
    {
        var result = await saleService.GetAsync(query, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SaleDto>>.Ok(result));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<SaleDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await saleService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<SaleDto>.Ok(result));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<SaleDto>>> Create(CreateSaleRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        var result = await idempotencyService.ExecuteAsync("Sale.Create", idempotencyKey, () => saleService.CreateAsync(request, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<SaleDto>.Ok(result, "Satış tamamlandı."));
    }

    [HttpPost("{id:int}/refund")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<RefundDto>>> Refund(int id, CreateRefundRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        var result = await idempotencyService.ExecuteAsync("Refund.Create", idempotencyKey, () => refundService.CreateAsync(id, request, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<RefundDto>.Ok(result, "İade tamamlandı."));
    }
}
