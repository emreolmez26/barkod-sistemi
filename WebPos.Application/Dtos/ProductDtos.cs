namespace WebPos.Application.Dtos;

public sealed record ProductDto(
    int Id,
    string Name,
    string Barcode,
    decimal PurchasePrice,
    decimal SalePrice,
    decimal StockQuantity,
    decimal MinimumStockQuantity,
    int CategoryId,
    string CategoryName,
    bool IsActive);

public sealed record ProductQuery(string? Search, int? CategoryId, bool? IsActive, int Page = 1, int PageSize = 20);

public sealed record CreateProductRequest(
    string Name,
    string Barcode,
    decimal PurchasePrice,
    decimal SalePrice,
    decimal StockQuantity,
    decimal MinimumStockQuantity,
    int CategoryId);

public sealed record UpdateProductRequest(
    string Name,
    string Barcode,
    decimal PurchasePrice,
    decimal SalePrice,
    decimal StockQuantity,
    decimal MinimumStockQuantity,
    int CategoryId,
    bool IsActive);
