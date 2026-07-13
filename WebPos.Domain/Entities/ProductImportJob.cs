namespace WebPos.Domain.Entities;

public sealed class ProductImportJob
{
    public int Id { get; set; }
    public string ImportKey { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Status { get; set; } = "Uploaded";
    public int TotalRows { get; set; }
    public int SuccessfulRows { get; set; }
    public int FailedRows { get; set; }
    public int SkippedRows { get; set; }
    public int UpdatedRows { get; set; }
    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public List<ProductImportError> Errors { get; set; } = [];
}
