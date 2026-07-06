using WebPos.Domain.Enums;

namespace WebPos.Application.Dtos;

public sealed record CreateRefundItemRequest(int SaleItemId, decimal Quantity, bool ReturnToStock);

public sealed record CreateRefundRequest(
    string Reason,
    PaymentMethod PaymentMethod,
    IReadOnlyList<CreateRefundItemRequest> Items);

public sealed record RefundItemDto(
    int Id,
    int SaleItemId,
    int ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    bool ReturnToStock);

public sealed record RefundPaymentDto(PaymentMethod PaymentMethod, decimal Amount);

public sealed record RefundDto(
    int Id,
    string RefundNumber,
    int SaleId,
    DateTime RefundDate,
    string UserFullName,
    decimal TotalAmount,
    string Reason,
    PaymentMethod PaymentMethod,
    IReadOnlyList<RefundItemDto> Items,
    IReadOnlyList<RefundPaymentDto> Payments);

public sealed record PaymentDto(PaymentMethod PaymentMethod, decimal Amount, DateTime CreatedAt);
