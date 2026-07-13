using WebPos.Domain.Enums;

namespace WebPos.Domain.Entities;

public sealed class SupplierPayment
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public int? PurchaseId { get; set; }
    public Purchase? Purchase { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public SupplierPaymentMethod PaymentMethod { get; set; }
    public decimal Amount { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Description { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
