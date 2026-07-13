using WebPos.Domain.Enums;

namespace WebPos.Application.Dtos;

public sealed record PurchaseQuery(
    DateTime? StartDate = null,
    DateTime? EndDate = null,
    int? SupplierId = null,
    string? DocumentNumber = null,
    PurchasePaymentStatus? PaymentStatus = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20);

public sealed record PurchaseListDto(
    int Id,
    string PurchaseNumber,
    DateTime PurchaseDate,
    int SupplierId,
    string SupplierName,
    string? DocumentNumber,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal RemainingAmount,
    PurchasePaymentStatus PaymentStatus,
    PurchaseStatus PurchaseStatus);

public sealed record PurchaseDto(
    int Id,
    string PurchaseNumber,
    DateTime PurchaseDate,
    int SupplierId,
    string SupplierName,
    string? DocumentNumber,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal RemainingAmount,
    PurchasePaymentStatus PaymentStatus,
    PurchaseStatus PurchaseStatus,
    string? Notes,
    string Cashier,
    IReadOnlyList<PurchaseItemDto> Items,
    IReadOnlyList<SupplierPaymentDto> Payments,
    IReadOnlyList<PurchaseReturnDto> Returns);

public sealed record PurchaseItemDto(
    int Id,
    int ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitCost,
    decimal DiscountAmount,
    decimal TaxRate,
    decimal TaxAmount,
    decimal LineTotal,
    decimal ReturnedQuantity,
    decimal ReturnableQuantity,
    decimal EnteredQuantity = 0,
    string? ScannedBarcode = null,
    decimal? UnitMultiplier = null);

public sealed record CreatePurchaseRequest(
    int SupplierId,
    DateTime? PurchaseDate,
    string? DocumentNumber,
    string? Notes,
    decimal InitialPaymentAmount,
    SupplierPaymentMethod? InitialPaymentMethod,
    IReadOnlyList<CreatePurchaseItemRequest> Items);

public sealed record CreatePurchaseItemRequest(
    int ProductId,
    decimal Quantity,
    decimal UnitCost,
    decimal DiscountAmount,
    decimal TaxRate,
    string? ScannedBarcode = null,
    decimal? UnitMultiplier = null);

public sealed record CreatePurchaseReturnRequest(
    string Reason,
    DateTime? ReturnDate,
    IReadOnlyList<CreatePurchaseReturnItemRequest> Items);

public sealed record CreatePurchaseReturnItemRequest(int PurchaseItemId, decimal Quantity);

public sealed record PurchaseReturnDto(
    int Id,
    string ReturnNumber,
    int PurchaseId,
    DateTime ReturnDate,
    decimal TotalAmount,
    string Reason,
    IReadOnlyList<PurchaseReturnItemDto> Items);

public sealed record PurchaseReturnItemDto(
    int Id,
    int PurchaseItemId,
    int ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitCost,
    decimal LineTotal);
