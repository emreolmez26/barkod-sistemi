using WebPos.Domain.Enums;

namespace WebPos.Application.Dtos;

public sealed record DailyReportDto(
    int SaleCount,
    decimal TotalRevenue,
    decimal CashTotal,
    decimal CardTotal,
    decimal AverageBasket,
    decimal TotalProductsSold);

public sealed record TopProductDto(int ProductId, string ProductName, decimal QuantitySold, decimal Revenue);

public sealed record LowStockProductDto(int ProductId, string Name, string Barcode, decimal StockQuantity, decimal MinimumStockQuantity);

public sealed record DateRangeReportDto(DateTime StartDate, DateTime EndDate, DailyReportDto Summary, IReadOnlyList<TopProductDto> TopProducts);
