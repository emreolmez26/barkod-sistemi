using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager")]
[Route("api/[controller]")]
public sealed class ReportsController(ReportService reportService) : ControllerBase
{
    [HttpGet("mobile-dashboard")]
    [Authorize(Policy = MobilePermissions.CanUseMobileDashboard)]
    public async Task<ActionResult<ApiResponse<MobileDashboardDto>>> MobileDashboard(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<MobileDashboardDto>.Ok(await reportService.MobileDashboardAsync(cancellationToken)));
    }

    [HttpGet("today")]
    public async Task<ActionResult<ApiResponse<DailyReportDto>>> Today(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<DailyReportDto>.Ok(await reportService.TodayAsync(cancellationToken)));
    }

    [HttpGet("daily")]
    public async Task<ActionResult<ApiResponse<DailyReportDto>>> Daily([FromQuery] DateTime date, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<DailyReportDto>.Ok(await reportService.DailyAsync(date, cancellationToken)));
    }

    [HttpGet("date-range")]
    public async Task<ActionResult<ApiResponse<DateRangeReportDto>>> DateRange([FromQuery] DateTime startDate, [FromQuery] DateTime endDate, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<DateRangeReportDto>.Ok(await reportService.DateRangeAsync(startDate, endDate, cancellationToken)));
    }

    [HttpGet("top-products")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TopProductDto>>>> TopProducts(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<TopProductDto>>.Ok(await reportService.TopProductsAsync(cancellationToken)));
    }

    [HttpGet("low-stock")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LowStockProductDto>>>> LowStock(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<LowStockProductDto>>.Ok(await reportService.LowStockAsync(cancellationToken)));
    }

    [HttpGet("purchases-summary")]
    public async Task<ActionResult<ApiResponse<PurchaseReportDto>>> PurchaseSummary([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<PurchaseReportDto>.Ok(await reportService.PurchaseSummaryAsync(startDate, endDate, cancellationToken)));
    }

    [HttpGet("customers-summary")]
    public async Task<ActionResult<ApiResponse<CustomerReportDto>>> CustomerSummary(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<CustomerReportDto>.Ok(await reportService.CustomerSummaryAsync(cancellationToken)));
    }
}
