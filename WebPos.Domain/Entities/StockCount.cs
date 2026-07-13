using WebPos.Domain.Enums;

namespace WebPos.Domain.Entities;

public sealed class StockCount
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public StockCountStatus Status { get; set; } = StockCountStatus.Open;
    public int StartedByUserId { get; set; }
    public User? StartedByUser { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public List<StockCountItem> Items { get; set; } = [];
}
