using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Policy = MobilePermissions.CanUseMobileStockCount)]
[Route("api/stock-counts")]
public sealed class StockCountsController(StockCountService stockCountService) : ControllerBase
{
    [HttpGet("open")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StockCountDto>>>> Open(CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<StockCountDto>>.Ok(await stockCountService.GetOpenAsync(cancellationToken)));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<StockCountDto>>> Get(int id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<StockCountDto>.Ok(await stockCountService.GetAsync(id, cancellationToken)));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<StockCountDto>>> Create(CreateStockCountRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<StockCountDto>.Ok(await stockCountService.CreateAsync(request, cancellationToken), "Stok sayımı başlatıldı."));

    [HttpPut("{id:int}/items/by-barcode")]
    public async Task<ActionResult<ApiResponse<StockCountItemDto>>> Count(int id, CountStockByBarcodeRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<StockCountItemDto>.Ok(await stockCountService.CountByBarcodeAsync(id, request, cancellationToken), "Sayım satırı kaydedildi."));

    [HttpPost("{id:int}/complete")]
    public async Task<ActionResult<ApiResponse<StockCountDto>>> Complete(int id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<StockCountDto>.Ok(await stockCountService.CompleteAsync(id, cancellationToken), "Stok sayımı tamamlandı."));
}
