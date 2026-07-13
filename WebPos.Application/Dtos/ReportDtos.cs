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

public sealed record PurchaseReportDto(
    DateTime StartDate,
    DateTime EndDate,
    decimal TotalPurchases,
    decimal SupplierPayments,
    decimal PurchaseReturns,
    decimal TotalSupplierDebt,
    IReadOnlyList<SupplierPurchaseTotalDto> SupplierPurchases,
    IReadOnlyList<TopPurchasedProductDto> TopPurchasedProducts);

public sealed record SupplierPurchaseTotalDto(int SupplierId, string SupplierName, decimal TotalAmount);

public sealed record TopPurchasedProductDto(int ProductId, string ProductName, decimal QuantityPurchased, decimal TotalAmount);

public sealed record CustomerReportDto(
    decimal TotalReceivable,
    decimal OverdueReceivable,
    decimal TodayCollections,
    IReadOnlyList<CustomerBalanceReportDto> CustomerBalances,
    IReadOnlyList<OverdueReceivableDto> OverdueReceivables);

public sealed record CustomerBalanceReportDto(int CustomerId, string CustomerName, string Phone, decimal Balance);

public sealed record OverdueReceivableDto(int CustomerId, string CustomerName, decimal Amount, DateTime DueDate);
