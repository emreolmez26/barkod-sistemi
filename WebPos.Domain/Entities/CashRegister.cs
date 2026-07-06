namespace WebPos.Domain.Entities;

public sealed class CashRegister
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public List<CashSession> Sessions { get; set; } = [];
}
