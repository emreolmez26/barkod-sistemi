using WebPos.Domain.Enums;

namespace WebPos.Domain.Entities;

public sealed class CustomerCollection
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime CollectionDate { get; set; } = DateTime.UtcNow;
    public CustomerCollectionMethod PaymentMethod { get; set; }
    public decimal Amount { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Description { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int? CashSessionId { get; set; }
    public CashSession? CashSession { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
