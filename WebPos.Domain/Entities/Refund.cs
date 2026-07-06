using WebPos.Domain.Enums;

namespace WebPos.Domain.Entities;

public sealed class Refund
{
    public int Id { get; set; }
    public string RefundNumber { get; set; } = string.Empty;
    public int SaleId { get; set; }
    public Sale? Sale { get; set; }
    public DateTime RefundDate { get; set; } = DateTime.UtcNow;
    public int UserId { get; set; }
    public User? User { get; set; }
    public decimal TotalAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public PaymentMethod PaymentMethod { get; set; }
    public List<RefundItem> Items { get; set; } = [];
    public List<RefundPayment> Payments { get; set; } = [];
}
