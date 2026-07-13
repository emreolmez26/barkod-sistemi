namespace WebPos.Application.Dtos;

public enum ProductImportDuplicateStrategy
{
    Skip = 1,
    PriceUpdate = 2,
    PriceAndStockUpdate = 3,
    UpdateAllowedFields = 4
}

public sealed record ProductImportRowDto(
    int RowNumber,
    string? ProductCode,
    string Barcode,
    string Name,
    string? Brand,
    string? Category,
    decimal PurchasePrice,
    decimal SalePrice,
    decimal StockQuantity,
    decimal MinimumStockQuantity,
    string? Unit,
    bool IsActive,
    string? Barcode2 = null,
    string? Barcode3 = null,
    string? PackageBarcode = null,
    decimal? PackageMultiplier = null,
    string? SupplierBarcode = null);

public sealed record FinalizeProductImportRequest(
    string ImportKey,
    string FileName,
    ProductImportDuplicateStrategy DuplicateStrategy,
    IReadOnlyList<ProductImportRowDto> Rows);

public sealed record ProductImportErrorDto(
    int RowNumber,
    string Barcode,
    string ProductName,
    string ErrorCode,
    string ErrorMessage);

public sealed record ProductImportJobDto(
    int Id,
    string ImportKey,
    string FileName,
    string Status,
    int TotalRows,
    int SuccessfulRows,
    int FailedRows,
    int SkippedRows,
    int UpdatedRows,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    IReadOnlyList<ProductImportErrorDto> Errors);

public sealed record ProductImportTemplateColumnDto(string Field, string TurkishHeader, bool Required);
