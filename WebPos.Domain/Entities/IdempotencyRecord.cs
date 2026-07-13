namespace WebPos.Domain.Entities;

public sealed class IdempotencyRecord
{
    public int Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string OperationType { get; set; } = string.Empty;
    public int UserId { get; set; }
    public int ResponseCode { get; set; }
    public int? ResourceId { get; set; }
    public string? ResponseJson { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
}
