using WebPos.Domain.Enums;

namespace WebPos.Application.Dtos;

public sealed record StockCountDto(
    int Id,
    string Name,
    StockCountStatus Status,
    DateTime StartedAt,
    DateTime? CompletedAt,
    int TotalItems,
    IReadOnlyList<StockCountItemDto> Items);

public sealed record StockCountItemDto(
    int Id,
    int ProductId,
    string ProductName,
    decimal ExpectedQuantity,
    decimal CountedQuantity,
    decimal EnteredQuantity,
    string ScannedBarcode,
    BarcodeType BarcodeType,
    decimal UnitMultiplier,
    string Unit,
    DateTime UpdatedAt);

public sealed record CreateStockCountRequest(string Name);
public sealed record CountStockByBarcodeRequest(string Barcode, decimal Quantity);

public sealed record WasteRecordDto(
    int Id,
    int ProductId,
    string ProductName,
    decimal Quantity,
    decimal EnteredQuantity,
    string ScannedBarcode,
    BarcodeType BarcodeType,
    decimal UnitMultiplier,
    WasteReason Reason,
    string? Note,
    DateTime CreatedAt);

public sealed record CreateWasteRequest(string Barcode, decimal Quantity, WasteReason Reason, string? Note);

public sealed record MobileDashboardDto(
    decimal TodayRevenue,
    int TodaySaleCount,
    decimal CashSales,
    decimal CardSales,
    decimal CreditSales,
    decimal TodayCollections,
    int CriticalStockCount,
    decimal OverdueReceivable,
    decimal TotalSupplierDebt);

public sealed record MobileProductLookupDto(
    int ProductId,
    string ProductName,
    string Barcode,
    BarcodeType BarcodeType,
    decimal UnitMultiplier,
    bool IsPrimary,
    decimal SalePrice,
    decimal? PurchasePrice,
    decimal StockQuantity,
    decimal MinimumStockQuantity,
    string CategoryName,
    bool IsActive,
    string Brand,
    string Unit);
