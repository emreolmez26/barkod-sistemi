using Microsoft.EntityFrameworkCore;
using WebPos.Domain.Entities;

namespace WebPos.Application.Contracts;

public interface IAppDbContext
{
    DbSet<Category> Categories { get; }
    DbSet<Product> Products { get; }
    DbSet<Sale> Sales { get; }
    DbSet<SaleItem> SaleItems { get; }
    DbSet<Payment> Payments { get; }
    DbSet<Refund> Refunds { get; }
    DbSet<RefundItem> RefundItems { get; }
    DbSet<RefundPayment> RefundPayments { get; }
    DbSet<StockMovement> StockMovements { get; }
    DbSet<CashRegister> CashRegisters { get; }
    DbSet<CashSession> CashSessions { get; }
    DbSet<CashTransaction> CashTransactions { get; }
    DbSet<HeldSale> HeldSales { get; }
    DbSet<HeldSaleItem> HeldSaleItems { get; }
    DbSet<User> Users { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
