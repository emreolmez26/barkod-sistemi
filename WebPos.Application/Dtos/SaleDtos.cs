using WebPos.Domain.Enums;

namespace WebPos.Application.Dtos;

public sealed record CreateSaleItemRequest(int ProductId, decimal Quantity);
public sealed record CreateSalePaymentRequest(PaymentMethod PaymentMethod, decimal Amount);

public sealed record CreateSaleRequest(
    PaymentMethod PaymentMethod,
    decimal DiscountAmount,
    IReadOnlyList<CreateSaleItemRequest> Items,
    IReadOnlyList<CreateSalePaymentRequest>? Payments = null);

public sealed record SaleItemDto(
    int Id,
    int ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    decimal RefundedQuantity,
    decimal RefundableQuantity);

public sealed record SaleDto(
    int Id,
    string SaleNumber,
    DateTime SaleDate,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TotalAmount,
    PaymentMethod PaymentMethod,
    SaleStatus Status,
    string Cashier,
    IReadOnlyList<SaleItemDto> Items,
    IReadOnlyList<PaymentDto> Payments,
    IReadOnlyList<RefundDto> Refunds);

public sealed record SaleQuery(DateTime? StartDate, DateTime? EndDate, PaymentMethod? PaymentMethod, SaleStatus? Status, int? UserId);
