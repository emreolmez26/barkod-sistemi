using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager,Cashier")]
[Route("api/[controller]")]
public sealed class CustomersController(CustomerService customerService, IdempotencyService idempotencyService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<CustomerDto>>>> Get([FromQuery] CustomerQuery query, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<PagedResult<CustomerDto>>.Ok(await customerService.GetAsync(query, cancellationToken)));
    }

    [HttpGet("active")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CustomerDto>>>> Active([FromQuery] string? search, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<CustomerDto>>.Ok(await customerService.GetActiveAsync(search, cancellationToken)));
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<CustomerDetailDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<CustomerDetailDto>.Ok(await customerService.GetByIdAsync(id, cancellationToken)));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> Create(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<CustomerDto>.Ok(await customerService.CreateAsync(request, cancellationToken), "Müşteri oluşturuldu."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> Update(int id, UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<CustomerDto>.Ok(await customerService.UpdateAsync(id, request, cancellationToken), "Müşteri güncellendi."));
    }

    [HttpPost("{id:int}/collections")]
    [Authorize(Policy = MobilePermissions.CanUseMobileCustomerCollection)]
    public async Task<ActionResult<ApiResponse<CustomerCollectionDto>>> Collection(int id, CreateCustomerCollectionRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        var result = await idempotencyService.ExecuteAsync("Customer.Collection", idempotencyKey, () => customerService.CreateCollectionAsync(id, request, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<CustomerCollectionDto>.Ok(result, "Tahsilat kaydedildi."));
    }
}
