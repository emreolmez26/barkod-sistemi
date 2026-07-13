using WebPos.Domain.Enums;

namespace WebPos.Domain.Entities;

public sealed class Sale
{
    public int Id { get; set; }
    public string SaleNumber { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; } = DateTime.UtcNow;
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime? DueDate { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public SaleStatus Status { get; set; } = SaleStatus.Completed;
    public List<SaleItem> Items { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
    public List<Refund> Refunds { get; set; } = [];
}
