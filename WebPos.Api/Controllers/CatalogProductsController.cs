using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager,Cashier")]
[Route("api/catalog-products")]
public sealed class CatalogProductsController(CatalogProductService catalogProductService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<CatalogProductDto>>>> Get([FromQuery] CatalogProductQuery query, CancellationToken cancellationToken)
    {
        var result = await catalogProductService.GetAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<CatalogProductDto>>.Ok(result));
    }

    [HttpGet("barcode/{barcode}")]
    public async Task<ActionResult<ApiResponse<CatalogProductDto>>> GetByBarcode(string barcode, CancellationToken cancellationToken)
    {
        var result = await catalogProductService.GetByBarcodeAsync(barcode, cancellationToken);
        return Ok(ApiResponse<CatalogProductDto>.Ok(result));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<CatalogProductDto>>> Create(CreateCatalogProductRequest request, CancellationToken cancellationToken)
    {
        var result = await catalogProductService.CreateAsync(request, cancellationToken);
        return Ok(ApiResponse<CatalogProductDto>.Ok(result, "Katalog ürünü kaydedildi."));
    }
}
