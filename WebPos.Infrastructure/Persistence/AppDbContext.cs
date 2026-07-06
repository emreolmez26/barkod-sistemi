using Microsoft.EntityFrameworkCore;
using WebPos.Application.Contracts;
using WebPos.Domain.Entities;

namespace WebPos.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext, IUnitOfWork
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<RefundItem> RefundItems => Set<RefundItem>();
    public DbSet<RefundPayment> RefundPayments => Set<RefundPayment>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<CashRegister> CashRegisters => Set<CashRegister>();
    public DbSet<CashSession> CashSessions => Set<CashSession>();
    public DbSet<CashTransaction> CashTransactions => Set<CashTransaction>();
    public DbSet<HeldSale> HeldSales => Set<HeldSale>();
    public DbSet<HeldSaleItem> HeldSaleItems => Set<HeldSaleItem>();
    public DbSet<User> Users => Set<User>();

    public async Task ExecuteInTransactionAsync(Func<Task> operation, CancellationToken cancellationToken = default)
    {
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await operation();
        await transaction.CommitAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Barcode).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => x.Barcode).IsUnique();
            entity.Property(x => x.PurchasePrice).HasPrecision(18, 2);
            entity.Property(x => x.SalePrice).HasPrecision(18, 2);
            entity.Property(x => x.StockQuantity).HasPrecision(18, 3);
            entity.Property(x => x.MinimumStockQuantity).HasPrecision(18, 3);
            entity.HasOne(x => x.Category).WithMany(x => x.Products).HasForeignKey(x => x.CategoryId);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(160).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Role).HasConversion<string>().HasMaxLength(40);
            entity.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Sale>(entity =>
        {
            entity.Property(x => x.SaleNumber).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.SaleNumber).IsUnique();
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
            entity.HasOne(x => x.User).WithMany(x => x.Sales).HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<SaleItem>(entity =>
        {
            entity.Property(x => x.ProductNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);
            entity.HasOne(x => x.Sale).WithMany(x => x.Items).HasForeignKey(x => x.SaleId);
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.HasOne(x => x.Sale).WithMany(x => x.Payments).HasForeignKey(x => x.SaleId);
        });

        modelBuilder.Entity<Refund>(entity =>
        {
            entity.Property(x => x.RefundNumber).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.RefundNumber).IsUnique();
            entity.Property(x => x.Reason).HasMaxLength(300).IsRequired();
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(40);
            entity.HasOne(x => x.Sale).WithMany(x => x.Refunds).HasForeignKey(x => x.SaleId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<RefundItem>(entity =>
        {
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);
            entity.HasOne(x => x.Refund).WithMany(x => x.Items).HasForeignKey(x => x.RefundId);
            entity.HasOne(x => x.SaleItem).WithMany().HasForeignKey(x => x.SaleItemId);
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<RefundPayment>(entity =>
        {
            entity.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.HasOne(x => x.Refund).WithMany(x => x.Payments).HasForeignKey(x => x.RefundId);
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.Property(x => x.MovementType).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.PreviousStock).HasPrecision(18, 3);
            entity.Property(x => x.NewStock).HasPrecision(18, 3);
            entity.Property(x => x.ReferenceType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(300);
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<CashRegister>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
        });

        modelBuilder.Entity<CashSession>(entity =>
        {
            entity.Property(x => x.OpeningBalance).HasPrecision(18, 2);
            entity.Property(x => x.ExpectedCash).HasPrecision(18, 2);
            entity.Property(x => x.CountedCash).HasPrecision(18, 2);
            entity.Property(x => x.Difference).HasPrecision(18, 2);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
            entity.HasOne(x => x.CashRegister).WithMany(x => x.Sessions).HasForeignKey(x => x.CashRegisterId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<CashTransaction>(entity =>
        {
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.Description).HasMaxLength(300).IsRequired();
            entity.Property(x => x.ReferenceType).HasMaxLength(80);
            entity.HasOne(x => x.CashSession).WithMany(x => x.Transactions).HasForeignKey(x => x.CashSessionId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<HeldSale>(entity =>
        {
            entity.Property(x => x.HoldNumber).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.HoldNumber).IsUnique();
            entity.Property(x => x.Note).HasMaxLength(300);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<HeldSaleItem>(entity =>
        {
            entity.Property(x => x.ProductNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.HasOne(x => x.HeldSale).WithMany(x => x.Items).HasForeignKey(x => x.HeldSaleId);
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });
    }
}
