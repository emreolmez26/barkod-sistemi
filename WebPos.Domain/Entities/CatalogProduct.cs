namespace WebPos.Domain.Entities;

public sealed class CatalogProduct
{
    public int Id { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string DefaultCategoryName { get; set; } = string.Empty;
    public string Unit { get; set; } = "Adet";
    public string? PackageInfo { get; set; }
    public string? ImageUrl { get; set; }
    public string DataSource { get; set; } = "Manual";
    public string VerificationStatus { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
