using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Policy = MobilePermissions.CanUseMobileProductOnboarding)]
[Route("api/product-onboarding")]
public sealed class ProductOnboardingController(ProductOnboardingService onboardingService) : ControllerBase
{
    [HttpGet("sessions")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProductOnboardingSessionDto>>>> Sessions(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<ProductOnboardingSessionDto>>.Ok(await onboardingService.GetSessionsAsync(cancellationToken)));
    }

    [HttpPost("sessions")]
    public async Task<ActionResult<ApiResponse<ProductOnboardingSessionDto>>> CreateSession(CreateProductOnboardingSessionRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<ProductOnboardingSessionDto>.Ok(await onboardingService.CreateSessionAsync(request, cancellationToken), "Kurulum oturumu açıldı."));
    }

    [HttpPost("sessions/{id:int}/entries")]
    public async Task<ActionResult<ApiResponse<ProductOnboardingEntryDto>>> AddEntry(int id, AddProductOnboardingEntryRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<ProductOnboardingEntryDto>.Ok(await onboardingService.AddEntryAsync(id, request, cancellationToken), "Kurulum satırı kaydedildi."));
    }

    [HttpPost("sessions/{id:int}/complete")]
    public async Task<ActionResult<ApiResponse<ProductOnboardingSessionDto>>> Complete(int id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<ProductOnboardingSessionDto>.Ok(await onboardingService.CompleteAsync(id, cancellationToken), "Kurulum oturumu tamamlandı."));
    }
}
