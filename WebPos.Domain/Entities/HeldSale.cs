using WebPos.Domain.Enums;

namespace WebPos.Domain.Entities;

public sealed class HeldSale
{
    public int Id { get; set; }
    public string HoldNumber { get; set; } = string.Empty;
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime HeldAt { get; set; } = DateTime.UtcNow;
    public string? Note { get; set; }
    public HeldSaleStatus Status { get; set; } = HeldSaleStatus.Held;
    public List<HeldSaleItem> Items { get; set; } = [];
}
