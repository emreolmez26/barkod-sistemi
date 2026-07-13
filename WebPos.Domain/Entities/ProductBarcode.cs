using WebPos.Domain.Enums;

namespace WebPos.Domain.Entities;

public sealed class ProductBarcode
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public BarcodeType BarcodeType { get; set; } = BarcodeType.Retail;
    public decimal UnitMultiplier { get; set; } = 1;
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
