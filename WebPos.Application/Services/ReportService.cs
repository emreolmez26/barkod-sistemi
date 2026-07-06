using Microsoft.EntityFrameworkCore;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class ReportService(IAppDbContext db)
{
    public Task<DailyReportDto> TodayAsync(CancellationToken cancellationToken = default) => DailyAsync(DateTime.Today, cancellationToken);

    public async Task<DailyReportDto> DailyAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var start = date.Date;
        var end = start.AddDays(1);
        return await BuildSummaryAsync(start, end, cancellationToken);
    }

    public async Task<DateRangeReportDto> DateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
    {
        var start = startDate.Date;
        var end = endDate.Date.AddDays(1);
        var summary = await BuildSummaryAsync(start, end, cancellationToken);
        var top = await TopProductsAsync(start, end, 10, cancellationToken);
        return new DateRangeReportDto(start, end.AddDays(-1), summary, top);
    }

    public Task<IReadOnlyList<TopProductDto>> TopProductsAsync(CancellationToken cancellationToken = default)
    {
        return TopProductsAsync(null, null, 10, cancellationToken);
    }

    public async Task<IReadOnlyList<LowStockProductDto>> LowStockAsync(CancellationToken cancellationToken = default)
    {
        var products = await db.Products
            .Where(x => x.IsActive && x.StockQuantity <= x.MinimumStockQuantity)
            .Select(x => new LowStockProductDto(x.Id, x.Name, x.Barcode, x.StockQuantity, x.MinimumStockQuantity))
            .ToListAsync(cancellationToken);

        return products
            .OrderBy(x => x.StockQuantity)
            .ThenBy(x => x.Name)
            .ToList();
    }

    private async Task<DailyReportDto> BuildSummaryAsync(DateTime start, DateTime end, CancellationToken cancellationToken)
    {
        var sales = db.Sales.Where(x => x.Status == SaleStatus.Completed && x.SaleDate >= start && x.SaleDate < end);
        var saleCount = await sales.CountAsync(cancellationToken);
        var totalRevenue = await sales.SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0;
        var cashTotal = await sales.Where(x => x.PaymentMethod == PaymentMethod.Cash).SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0;
        var cardTotal = await sales.Where(x => x.PaymentMethod == PaymentMethod.Card).SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0;
        var totalProducts = await db.SaleItems.Where(x => x.Sale != null && x.Sale.Status == SaleStatus.Completed && x.Sale.SaleDate >= start && x.Sale.SaleDate < end).SumAsync(x => (decimal?)x.Quantity, cancellationToken) ?? 0;
        return new DailyReportDto(saleCount, totalRevenue, cashTotal, cardTotal, saleCount == 0 ? 0 : totalRevenue / saleCount, totalProducts);
    }

    private async Task<IReadOnlyList<TopProductDto>> TopProductsAsync(DateTime? start, DateTime? end, int limit, CancellationToken cancellationToken)
    {
        var saleItems = db.SaleItems
            .Where(x => x.Sale != null && x.Sale.Status == SaleStatus.Completed);

        if (start is not null)
        {
            saleItems = saleItems.Where(x => x.Sale!.SaleDate >= start.Value);
        }

        if (end is not null)
        {
            saleItems = saleItems.Where(x => x.Sale!.SaleDate < end.Value);
        }

        var rows = await saleItems
            .Select(x => new
            {
                x.ProductId,
                x.ProductNameSnapshot,
                x.Quantity,
                x.LineTotal
            })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => new { x.ProductId, x.ProductNameSnapshot })
            .Select(x => new TopProductDto(x.Key.ProductId, x.Key.ProductNameSnapshot, x.Sum(i => i.Quantity), x.Sum(i => i.LineTotal)))
            .OrderByDescending(x => x.QuantitySold)
            .ThenByDescending(x => x.Revenue)
            .Take(limit)
            .ToList();
    }
}
