using Microsoft.EntityFrameworkCore;
using WebPos.Domain.Entities;

namespace WebPos.Application.Contracts;

public interface IAppDbContext
{
    DbSet<Category> Categories { get; }
    DbSet<CatalogProduct> CatalogProducts { get; }
    DbSet<Product> Products { get; }
    DbSet<ProductBarcode> ProductBarcodes { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<ProductImportJob> ProductImportJobs { get; }
    DbSet<ProductImportError> ProductImportErrors { get; }
    DbSet<ProductOnboardingSession> ProductOnboardingSessions { get; }
    DbSet<ProductOnboardingEntry> ProductOnboardingEntries { get; }
    DbSet<Sale> Sales { get; }
    DbSet<SaleItem> SaleItems { get; }
    DbSet<Payment> Payments { get; }
    DbSet<Refund> Refunds { get; }
    DbSet<RefundItem> RefundItems { get; }
    DbSet<RefundPayment> RefundPayments { get; }
    DbSet<StockMovement> StockMovements { get; }
    DbSet<StockCount> StockCounts { get; }
    DbSet<StockCountItem> StockCountItems { get; }
    DbSet<WasteRecord> WasteRecords { get; }
    DbSet<CashRegister> CashRegisters { get; }
    DbSet<CashSession> CashSessions { get; }
    DbSet<CashTransaction> CashTransactions { get; }
    DbSet<HeldSale> HeldSales { get; }
    DbSet<HeldSaleItem> HeldSaleItems { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<SupplierTransaction> SupplierTransactions { get; }
    DbSet<Purchase> Purchases { get; }
    DbSet<PurchaseItem> PurchaseItems { get; }
    DbSet<SupplierPayment> SupplierPayments { get; }
    DbSet<PurchaseReturn> PurchaseReturns { get; }
    DbSet<PurchaseReturnItem> PurchaseReturnItems { get; }
    DbSet<Customer> Customers { get; }
    DbSet<CustomerTransaction> CustomerTransactions { get; }
    DbSet<CustomerCollection> CustomerCollections { get; }
    DbSet<IdempotencyRecord> IdempotencyRecords { get; }
    DbSet<User> Users { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
