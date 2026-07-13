namespace WebPos.Domain.Entities;

public sealed class ProductOnboardingSession
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public int StartedByUserId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public List<ProductOnboardingEntry> Entries { get; set; } = [];
}
