using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager,Cashier")]
[Route("api/held-sales")]
public sealed class HeldSalesController(HeldSaleService heldSaleService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<HeldSaleDto>>>> Get(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<HeldSaleDto>>.Ok(await heldSaleService.GetActiveAsync(cancellationToken)));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<HeldSaleDto>>> Hold(HoldSaleRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<HeldSaleDto>.Ok(await heldSaleService.HoldAsync(request, cancellationToken), "Satış beklemeye alındı."));
    }

    [HttpPost("{id:int}/recall")]
    public async Task<ActionResult<ApiResponse<HeldSaleDto>>> Recall(int id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<HeldSaleDto>.Ok(await heldSaleService.RecallAsync(id, cancellationToken), "Bekleyen satış geri çağrıldı."));
    }
}
