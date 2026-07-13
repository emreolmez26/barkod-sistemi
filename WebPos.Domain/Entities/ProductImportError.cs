namespace WebPos.Domain.Entities;

public sealed class ProductImportError
{
    public int Id { get; set; }
    public int ImportJobId { get; set; }
    public ProductImportJob? ImportJob { get; set; }
    public int RowNumber { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string ErrorCode { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}
