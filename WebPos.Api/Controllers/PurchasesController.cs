using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager")]
[Route("api/[controller]")]
public sealed class PurchasesController(PurchaseService purchaseService, SupplierService supplierService, IdempotencyService idempotencyService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<PurchaseListDto>>>> Get([FromQuery] PurchaseQuery query, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<PagedResult<PurchaseListDto>>.Ok(await purchaseService.GetAsync(query, cancellationToken)));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<PurchaseDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<PurchaseDto>.Ok(await purchaseService.GetByIdAsync(id, cancellationToken)));
    }

    [HttpPost]
    [Authorize(Policy = MobilePermissions.CanUseMobilePurchaseReceiving)]
    public async Task<ActionResult<ApiResponse<PurchaseDto>>> Create(CreatePurchaseRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        var result = await idempotencyService.ExecuteAsync("Purchase.Create", idempotencyKey, () => purchaseService.CreateAsync(request, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<PurchaseDto>.Ok(result, "Alış tamamlandı."));
    }

    [HttpPost("{id:int}/payments")]
    public async Task<ActionResult<ApiResponse<SupplierPaymentDto>>> Payment(int id, CreateSupplierPaymentRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        var purchase = await purchaseService.GetByIdAsync(id, cancellationToken);
        var normalized = request with { PurchaseId = id };
        var result = await idempotencyService.ExecuteAsync("Purchase.Payment", idempotencyKey, () => supplierService.CreatePaymentAsync(purchase.SupplierId, normalized, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<SupplierPaymentDto>.Ok(result, "Alış ödemesi kaydedildi."));
    }

    [HttpPost("{id:int}/returns")]
    public async Task<ActionResult<ApiResponse<PurchaseReturnDto>>> Return(int id, CreatePurchaseReturnRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        var result = await idempotencyService.ExecuteAsync("Purchase.Return", idempotencyKey, () => purchaseService.CreateReturnAsync(id, request, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<PurchaseReturnDto>.Ok(result, "Alış iadesi tamamlandı."));
    }
}
