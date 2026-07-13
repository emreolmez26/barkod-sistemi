namespace WebPos.Domain.Entities;

public sealed class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Unit { get; set; } = "Adet";
    public decimal PurchasePrice { get; set; }
    public decimal SalePrice { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal MinimumStockQuantity { get; set; }
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public int? CatalogProductId { get; set; }
    public CatalogProduct? CatalogProduct { get; set; }
    public bool IsActive { get; set; } = true;
    public List<ProductBarcode> Barcodes { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
