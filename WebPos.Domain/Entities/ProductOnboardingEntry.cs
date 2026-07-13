namespace WebPos.Domain.Entities;

public sealed class ProductOnboardingEntry
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public ProductOnboardingSession? Session { get; set; }
    public int? ProductId { get; set; }
    public Product? Product { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal SalePrice { get; set; }
    public decimal UnitMultiplier { get; set; } = 1;
    public string BarcodeType { get; set; } = "Retail";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
