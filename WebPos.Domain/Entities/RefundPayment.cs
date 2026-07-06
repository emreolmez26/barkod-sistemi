using WebPos.Domain.Enums;

namespace WebPos.Domain.Entities;

public sealed class RefundPayment
{
    public int Id { get; set; }
    public int RefundId { get; set; }
    public Refund? Refund { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public decimal Amount { get; set; }
}
