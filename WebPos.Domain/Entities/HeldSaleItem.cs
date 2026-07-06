namespace WebPos.Domain.Entities;

public sealed class HeldSaleItem
{
    public int Id { get; set; }
    public int HeldSaleId { get; set; }
    public HeldSale? HeldSale { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
}
