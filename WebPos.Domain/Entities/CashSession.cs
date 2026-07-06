using WebPos.Domain.Enums;

namespace WebPos.Domain.Entities;

public sealed class CashSession
{
    public int Id { get; set; }
    public int CashRegisterId { get; set; }
    public CashRegister? CashRegister { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime OpenedAt { get; set; } = DateTime.UtcNow;
    public decimal OpeningBalance { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal? ExpectedCash { get; set; }
    public decimal? CountedCash { get; set; }
    public decimal? Difference { get; set; }
    public CashSessionStatus Status { get; set; } = CashSessionStatus.Open;
    public List<CashTransaction> Transactions { get; set; } = [];
}
