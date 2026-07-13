using WebPos.Domain.Enums;

namespace WebPos.Domain.Entities;

public sealed class WasteRecord
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; }
    public decimal EnteredQuantity { get; set; }
    public string ScannedBarcode { get; set; } = string.Empty;
    public BarcodeType BarcodeType { get; set; } = BarcodeType.Retail;
    public decimal UnitMultiplier { get; set; } = 1;
    public WasteReason Reason { get; set; }
    public string? Note { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
