using Microsoft.EntityFrameworkCore;
using WebPos.Application.Contracts;
using WebPos.Domain.Entities;

namespace WebPos.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext, IUnitOfWork
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<CatalogProduct> CatalogProducts => Set<CatalogProduct>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductBarcode> ProductBarcodes => Set<ProductBarcode>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ProductImportJob> ProductImportJobs => Set<ProductImportJob>();
    public DbSet<ProductImportError> ProductImportErrors => Set<ProductImportError>();
    public DbSet<ProductOnboardingSession> ProductOnboardingSessions => Set<ProductOnboardingSession>();
    public DbSet<ProductOnboardingEntry> ProductOnboardingEntries => Set<ProductOnboardingEntry>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<RefundItem> RefundItems => Set<RefundItem>();
    public DbSet<RefundPayment> RefundPayments => Set<RefundPayment>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<StockCount> StockCounts => Set<StockCount>();
    public DbSet<StockCountItem> StockCountItems => Set<StockCountItem>();
    public DbSet<WasteRecord> WasteRecords => Set<WasteRecord>();
    public DbSet<CashRegister> CashRegisters => Set<CashRegister>();
    public DbSet<CashSession> CashSessions => Set<CashSession>();
    public DbSet<CashTransaction> CashTransactions => Set<CashTransaction>();
    public DbSet<HeldSale> HeldSales => Set<HeldSale>();
    public DbSet<HeldSaleItem> HeldSaleItems => Set<HeldSaleItem>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierTransaction> SupplierTransactions => Set<SupplierTransaction>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<PurchaseItem> PurchaseItems => Set<PurchaseItem>();
    public DbSet<SupplierPayment> SupplierPayments => Set<SupplierPayment>();
    public DbSet<PurchaseReturn> PurchaseReturns => Set<PurchaseReturn>();
    public DbSet<PurchaseReturnItem> PurchaseReturnItems => Set<PurchaseReturnItem>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerTransaction> CustomerTransactions => Set<CustomerTransaction>();
    public DbSet<CustomerCollection> CustomerCollections => Set<CustomerCollection>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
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

        modelBuilder.Entity<CatalogProduct>(entity =>
        {
            entity.Property(x => x.Barcode).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Brand).HasMaxLength(120);
            entity.Property(x => x.DefaultCategoryName).HasMaxLength(120);
            entity.Property(x => x.Unit).HasMaxLength(40).IsRequired();
            entity.Property(x => x.PackageInfo).HasMaxLength(160);
            entity.Property(x => x.ImageUrl).HasMaxLength(500);
            entity.Property(x => x.DataSource).HasMaxLength(80).IsRequired();
            entity.Property(x => x.VerificationStatus).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.Barcode).IsUnique();
            entity.HasIndex(x => x.Name);
            entity.HasIndex(x => x.Brand);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Barcode).HasMaxLength(64);
            entity.Property(x => x.Brand).HasMaxLength(120);
            entity.Property(x => x.Unit).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.Barcode);
            entity.HasIndex(x => x.Name);
            entity.HasIndex(x => x.IsActive);
            entity.HasIndex(x => x.CategoryId);
            entity.HasIndex(x => x.CatalogProductId);
            entity.Property(x => x.PurchasePrice).HasPrecision(18, 2);
            entity.Property(x => x.SalePrice).HasPrecision(18, 2);
            entity.Property(x => x.StockQuantity).HasPrecision(18, 3);
            entity.Property(x => x.MinimumStockQuantity).HasPrecision(18, 3);
            entity.HasOne(x => x.Category).WithMany(x => x.Products).HasForeignKey(x => x.CategoryId);
            entity.HasOne(x => x.CatalogProduct).WithMany().HasForeignKey(x => x.CatalogProductId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ProductBarcode>(entity =>
        {
            entity.Property(x => x.Barcode).HasMaxLength(64).IsRequired();
            entity.Property(x => x.BarcodeType).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.UnitMultiplier).HasPrecision(18, 3);
            entity.Property(x => x.Description).HasMaxLength(200);
            entity.HasIndex(x => x.Barcode).IsUnique().HasFilter("\"IsActive\" = 1");
            entity.HasIndex(x => new { x.ProductId, x.IsPrimary }).IsUnique().HasFilter("\"IsPrimary\" = 1 AND \"IsActive\" = 1");
            entity.HasOne(x => x.Product).WithMany(x => x.Barcodes).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.Property(x => x.EventType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EntityType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EntityId).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Details).HasMaxLength(2000);
            entity.HasIndex(x => new { x.EntityType, x.EntityId, x.CreatedAt });
            entity.HasIndex(x => new { x.EventType, x.CreatedAt });
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ProductImportJob>(entity =>
        {
            entity.Property(x => x.ImportKey).HasMaxLength(120).IsRequired();
            entity.Property(x => x.FileName).HasMaxLength(260).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.ImportKey).IsUnique();
            entity.HasIndex(x => x.CreatedAt);
            entity.HasMany(x => x.Errors).WithOne(x => x.ImportJob).HasForeignKey(x => x.ImportJobId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProductImportError>(entity =>
        {
            entity.Property(x => x.Barcode).HasMaxLength(64);
            entity.Property(x => x.ProductName).HasMaxLength(200);
            entity.Property(x => x.ErrorCode).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ErrorMessage).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => x.ImportJobId);
        });

        modelBuilder.Entity<ProductOnboardingSession>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => new { x.StartedByUserId, x.StartedAt });
            entity.HasMany(x => x.Entries).WithOne(x => x.Session).HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProductOnboardingEntry>(entity =>
        {
            entity.Property(x => x.Barcode).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.SalePrice).HasPrecision(18, 2);
            entity.Property(x => x.UnitMultiplier).HasPrecision(18, 3).HasDefaultValue(1);
            entity.Property(x => x.BarcodeType).HasMaxLength(40).IsRequired().HasDefaultValue("Retail");
            entity.HasIndex(x => new { x.SessionId, x.Barcode }).IsUnique();
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.SetNull);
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
            entity.HasIndex(x => x.SaleDate);
            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => x.CustomerId);
            entity.HasIndex(x => x.Status);
            entity.HasOne(x => x.User).WithMany(x => x.Sales).HasForeignKey(x => x.UserId);
            entity.HasOne(x => x.Customer).WithMany(x => x.Sales).HasForeignKey(x => x.CustomerId);
        });

        modelBuilder.Entity<SaleItem>(entity =>
        {
            entity.Property(x => x.ProductNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.CostPriceSnapshot).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);
            entity.Property(x => x.ScannedBarcode).HasMaxLength(64);
            entity.Property(x => x.UnitMultiplier).HasPrecision(18, 3);
            entity.HasIndex(x => x.SaleId);
            entity.HasIndex(x => x.ProductId);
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
            entity.HasIndex(x => x.SaleId);
            entity.HasIndex(x => x.RefundDate);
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
            entity.Property(x => x.ScannedBarcode).HasMaxLength(64);
            entity.Property(x => x.UnitMultiplier).HasPrecision(18, 3);
            entity.HasIndex(x => new { x.ProductId, x.CreatedAt });
            entity.HasIndex(x => x.MovementType);
            entity.HasIndex(x => new { x.ReferenceType, x.ReferenceId });
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<StockCount>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
            entity.HasIndex(x => new { x.Status, x.StartedAt });
            entity.HasOne(x => x.StartedByUser).WithMany().HasForeignKey(x => x.StartedByUserId);
            entity.HasMany(x => x.Items).WithOne(x => x.StockCount).HasForeignKey(x => x.StockCountId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StockCountItem>(entity =>
        {
            entity.Property(x => x.ExpectedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.CountedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.EnteredQuantity).HasPrecision(18, 3);
            entity.Property(x => x.ScannedBarcode).HasMaxLength(64).IsRequired();
            entity.Property(x => x.BarcodeType).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.UnitMultiplier).HasPrecision(18, 3);
            entity.HasIndex(x => new { x.StockCountId, x.ProductId }).IsUnique();
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<WasteRecord>(entity =>
        {
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.EnteredQuantity).HasPrecision(18, 3);
            entity.Property(x => x.ScannedBarcode).HasMaxLength(64).IsRequired();
            entity.Property(x => x.BarcodeType).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.UnitMultiplier).HasPrecision(18, 3);
            entity.Property(x => x.Reason).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Note).HasMaxLength(300);
            entity.HasIndex(x => new { x.ProductId, x.CreatedAt });
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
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
            entity.HasIndex(x => x.CashRegisterId);
            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.OpenedAt);
            entity.HasOne(x => x.CashRegister).WithMany(x => x.Sessions).HasForeignKey(x => x.CashRegisterId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<CashTransaction>(entity =>
        {
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.Description).HasMaxLength(300).IsRequired();
            entity.Property(x => x.ReferenceType).HasMaxLength(80);
            entity.HasIndex(x => new { x.CashSessionId, x.CreatedAt });
            entity.HasIndex(x => x.Type);
            entity.HasOne(x => x.CashSession).WithMany(x => x.Transactions).HasForeignKey(x => x.CashSessionId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<HeldSale>(entity =>
        {
            entity.Property(x => x.HoldNumber).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.HoldNumber).IsUnique();
            entity.Property(x => x.Note).HasMaxLength(300);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.HeldAt);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<HeldSaleItem>(entity =>
        {
            entity.Property(x => x.ProductNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.HasOne(x => x.HeldSale).WithMany(x => x.Items).HasForeignKey(x => x.HeldSaleId);
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.ContactPerson).HasMaxLength(160);
            entity.Property(x => x.Phone).HasMaxLength(40);
            entity.Property(x => x.Email).HasMaxLength(160);
            entity.Property(x => x.TaxOffice).HasMaxLength(120);
            entity.Property(x => x.TaxNumber).HasMaxLength(60);
            entity.Property(x => x.Address).HasMaxLength(500);
            entity.Property(x => x.Notes).HasMaxLength(500);
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => x.IsActive);
        });

        modelBuilder.Entity<SupplierTransaction>(entity =>
        {
            entity.Property(x => x.TransactionType).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.Debit).HasPrecision(18, 2);
            entity.Property(x => x.Credit).HasPrecision(18, 2);
            entity.Property(x => x.BalanceAfter).HasPrecision(18, 2);
            entity.Property(x => x.ReferenceType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(300).IsRequired();
            entity.HasIndex(x => new { x.SupplierId, x.CreatedAt });
            entity.HasIndex(x => x.TransactionType);
            entity.HasOne(x => x.Supplier).WithMany(x => x.Transactions).HasForeignKey(x => x.SupplierId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<Purchase>(entity =>
        {
            entity.Property(x => x.PurchaseNumber).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.PurchaseNumber).IsUnique();
            entity.Property(x => x.DocumentNumber).HasMaxLength(80);
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            entity.Property(x => x.TaxAmount).HasPrecision(18, 2);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.Property(x => x.PaidAmount).HasPrecision(18, 2);
            entity.Property(x => x.RemainingAmount).HasPrecision(18, 2);
            entity.Property(x => x.PaymentStatus).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.PurchaseStatus).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Notes).HasMaxLength(500);
            entity.HasIndex(x => x.SupplierId);
            entity.HasIndex(x => x.PurchaseDate);
            entity.HasIndex(x => x.PaymentStatus);
            entity.HasOne(x => x.Supplier).WithMany(x => x.Purchases).HasForeignKey(x => x.SupplierId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<PurchaseItem>(entity =>
        {
            entity.Property(x => x.ProductNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.EnteredQuantity).HasPrecision(18, 3);
            entity.Property(x => x.ScannedBarcode).HasMaxLength(64);
            entity.Property(x => x.UnitMultiplier).HasPrecision(18, 3);
            entity.Property(x => x.UnitCost).HasPrecision(18, 2);
            entity.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            entity.Property(x => x.TaxRate).HasPrecision(18, 2);
            entity.Property(x => x.TaxAmount).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);
            entity.HasIndex(x => x.PurchaseId);
            entity.HasIndex(x => x.ProductId);
            entity.HasOne(x => x.Purchase).WithMany(x => x.Items).HasForeignKey(x => x.PurchaseId);
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<SupplierPayment>(entity =>
        {
            entity.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.ReferenceNumber).HasMaxLength(80);
            entity.Property(x => x.Description).HasMaxLength(300);
            entity.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId);
            entity.HasOne(x => x.Purchase).WithMany(x => x.Payments).HasForeignKey(x => x.PurchaseId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<PurchaseReturn>(entity =>
        {
            entity.Property(x => x.ReturnNumber).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.ReturnNumber).IsUnique();
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.Property(x => x.Reason).HasMaxLength(300).IsRequired();
            entity.HasOne(x => x.Purchase).WithMany(x => x.Returns).HasForeignKey(x => x.PurchaseId);
            entity.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<PurchaseReturnItem>(entity =>
        {
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitCost).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);
            entity.HasOne(x => x.PurchaseReturn).WithMany(x => x.Items).HasForeignKey(x => x.PurchaseReturnId);
            entity.HasOne(x => x.PurchaseItem).WithMany().HasForeignKey(x => x.PurchaseItemId);
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.CustomerType).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Phone).HasMaxLength(40);
            entity.Property(x => x.Email).HasMaxLength(160);
            entity.Property(x => x.TaxOffice).HasMaxLength(120);
            entity.Property(x => x.TaxNumber).HasMaxLength(60);
            entity.Property(x => x.Address).HasMaxLength(500);
            entity.Property(x => x.Notes).HasMaxLength(500);
            entity.Property(x => x.CreditLimit).HasPrecision(18, 2);
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => x.Phone);
            entity.HasIndex(x => x.IsActive);
        });

        modelBuilder.Entity<CustomerTransaction>(entity =>
        {
            entity.Property(x => x.TransactionType).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Debit).HasPrecision(18, 2);
            entity.Property(x => x.Credit).HasPrecision(18, 2);
            entity.Property(x => x.BalanceAfter).HasPrecision(18, 2);
            entity.Property(x => x.ReferenceType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(300).IsRequired();
            entity.HasIndex(x => new { x.CustomerId, x.CreatedAt });
            entity.HasIndex(x => x.DueDate);
            entity.HasIndex(x => x.TransactionType);
            entity.HasOne(x => x.Customer).WithMany(x => x.Transactions).HasForeignKey(x => x.CustomerId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<CustomerCollection>(entity =>
        {
            entity.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.ReferenceNumber).HasMaxLength(80);
            entity.Property(x => x.Description).HasMaxLength(300);
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            entity.HasOne(x => x.CashSession).WithMany().HasForeignKey(x => x.CashSessionId);
        });

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.Property(x => x.Key).HasMaxLength(120).IsRequired();
            entity.Property(x => x.OperationType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ResponseJson).HasMaxLength(8000);
            entity.HasIndex(x => new { x.OperationType, x.Key }).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.CreatedAt });
        });
    }
}
