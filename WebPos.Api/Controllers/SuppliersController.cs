using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager")]
[Route("api/[controller]")]
public sealed class SuppliersController(SupplierService supplierService, IdempotencyService idempotencyService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<SupplierDto>>>> Get([FromQuery] SupplierQuery query, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<PagedResult<SupplierDto>>.Ok(await supplierService.GetAsync(query, cancellationToken)));
    }

    [HttpGet("active")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SupplierDto>>>> Active(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<SupplierDto>>.Ok(await supplierService.GetActiveAsync(cancellationToken)));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<SupplierDetailDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<SupplierDetailDto>.Ok(await supplierService.GetByIdAsync(id, cancellationToken)));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<SupplierDto>>> Create(CreateSupplierRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<SupplierDto>.Ok(await supplierService.CreateAsync(request, cancellationToken), "Tedarikçi oluşturuldu."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<SupplierDto>>> Update(int id, UpdateSupplierRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<SupplierDto>.Ok(await supplierService.UpdateAsync(id, request, cancellationToken), "Tedarikçi güncellendi."));
    }

    [HttpPost("{id:int}/payments")]
    public async Task<ActionResult<ApiResponse<SupplierPaymentDto>>> Payment(int id, CreateSupplierPaymentRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        var result = await idempotencyService.ExecuteAsync("Supplier.Payment", idempotencyKey, () => supplierService.CreatePaymentAsync(id, request, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<SupplierPaymentDto>.Ok(result, "Tedarikçi ödemesi kaydedildi."));
    }
}
