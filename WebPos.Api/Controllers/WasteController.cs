using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Policy = MobilePermissions.CanUseMobileWaste)]
[Route("api/waste")]
public sealed class WasteController(WasteService wasteService, IdempotencyService idempotencyService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ApiResponse<WasteRecordDto>>> Create(
        CreateWasteRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await idempotencyService.ExecuteAsync(
            "Waste.Create", idempotencyKey, () => wasteService.CreateAsync(request, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<WasteRecordDto>.Ok(result, "Fire/zayi kaydedildi."));
    }
}
