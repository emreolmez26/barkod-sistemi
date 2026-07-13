using WebPos.Domain.Enums;

namespace WebPos.Application.Dtos;

public sealed record ProductDto(
    int Id,
    string Name,
    string Barcode,
    string Brand,
    string Unit,
    decimal PurchasePrice,
    decimal SalePrice,
    decimal StockQuantity,
    decimal MinimumStockQuantity,
    int CategoryId,
    string CategoryName,
    int? CatalogProductId,
    bool IsActive);

public sealed record ProductQuery(string? Search, int? CategoryId, bool? IsActive, int Page = 1, int PageSize = 20);

public sealed record BarcodeLookupDto(
    int ProductId,
    string ProductName,
    string Barcode,
    BarcodeType BarcodeType,
    decimal UnitMultiplier,
    bool IsPrimary,
    decimal SalePrice,
    decimal PurchasePrice,
    decimal StockQuantity,
    string CategoryName,
    bool IsActive,
    string Brand,
    string Unit,
    int CategoryId,
    decimal MinimumStockQuantity,
    int? CatalogProductId)
{
    public int Id => ProductId;
    public string Name => ProductName;
}

public sealed record ProductBarcodeDto(
    int Id,
    int ProductId,
    string Barcode,
    BarcodeType BarcodeType,
    decimal UnitMultiplier,
    bool IsPrimary,
    bool IsActive,
    string? Description,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record CreateProductBarcodeRequest(string Barcode, BarcodeType BarcodeType, decimal UnitMultiplier, bool IsPrimary, string? Description);
public sealed record UpdateProductBarcodeRequest(string Barcode, BarcodeType BarcodeType, decimal UnitMultiplier, bool IsPrimary, bool IsActive, string? Description);

public sealed record QuickCreateProductFromBarcodeRequest(
    string Barcode,
    string Name,
    int CategoryId,
    string? Unit,
    decimal PurchasePrice,
    decimal SalePrice,
    decimal StockQuantity,
    decimal MinimumStockQuantity,
    string? Brand = null,
    int? CatalogProductId = null);

public sealed record CreateProductRequest(
    string Name,
    string Barcode,
    decimal PurchasePrice,
    decimal SalePrice,
    decimal StockQuantity,
    decimal MinimumStockQuantity,
    int CategoryId,
    string? Brand = null,
    string? Unit = null,
    int? CatalogProductId = null);

public sealed record UpdateProductRequest(
    string Name,
    string Barcode,
    decimal PurchasePrice,
    decimal SalePrice,
    decimal StockQuantity,
    decimal MinimumStockQuantity,
    int CategoryId,
    bool IsActive,
    string? Brand = null,
    string? Unit = null,
    int? CatalogProductId = null);

public sealed record CatalogProductDto(
    int Id,
    string Barcode,
    string Name,
    string Brand,
    string DefaultCategoryName,
    string Unit,
    string? PackageInfo,
    string? ImageUrl,
    string DataSource,
    string VerificationStatus);

public sealed record CatalogProductQuery(string? Search, int Page = 1, int PageSize = 20);

public sealed record CreateCatalogProductRequest(
    string Barcode,
    string Name,
    string? Brand,
    string? DefaultCategoryName,
    string? Unit,
    string? PackageInfo = null,
    string? ImageUrl = null,
    string? DataSource = null,
    string? VerificationStatus = null);
