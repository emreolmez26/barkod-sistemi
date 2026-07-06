namespace WebPos.Domain.Entities;

public sealed class RefundItem
{
    public int Id { get; set; }
    public int RefundId { get; set; }
    public Refund? Refund { get; set; }
    public int SaleItemId { get; set; }
    public SaleItem? SaleItem { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public bool ReturnToStock { get; set; }
}
