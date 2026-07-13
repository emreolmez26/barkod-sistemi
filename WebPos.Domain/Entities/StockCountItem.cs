using WebPos.Domain.Enums;

namespace WebPos.Domain.Entities;

public sealed class StockCountItem
{
    public int Id { get; set; }
    public int StockCountId { get; set; }
    public StockCount? StockCount { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal ExpectedQuantity { get; set; }
    public decimal CountedQuantity { get; set; }
    public decimal EnteredQuantity { get; set; }
    public string ScannedBarcode { get; set; } = string.Empty;
    public BarcodeType BarcodeType { get; set; } = BarcodeType.Retail;
    public decimal UnitMultiplier { get; set; } = 1;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
