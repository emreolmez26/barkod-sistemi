using FluentAssertions;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;
using WebPos.Infrastructure.Persistence;

namespace WebPos.Tests;

public sealed class PurchaseServiceTests
{
    [Fact]
    public async Task Supplier_can_be_created()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedUserAndCashAsync(db);

        var supplierService = SupplierService(db);
        var supplier = await supplierService.CreateAsync(new CreateSupplierRequest("SUP-1", "Tedarikçi", null, "555", null, null, "123", null, null));

        supplier.Code.Should().Be("SUP-1");
        supplier.CurrentBalance.Should().Be(0);
    }

    [Fact]
    public async Task Cannot_create_purchase_with_passive_supplier()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, supplierActive: false);

        var purchaseService = PurchaseService(db);
        var act = () => purchaseService.CreateAsync(PurchaseRequest());

        await act.Should().ThrowAsync<AppException>().WithMessage("Pasif veya bulunamayan tedarikçi ile alış yapılamaz.");
    }

    [Fact]
    public async Task Purchase_increases_stock_creates_movement_and_supplier_debt()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, stock: 31);

        var purchase = await PurchaseService(db).CreateAsync(PurchaseRequest(quantity: 100, unitCost: 20));

        db.Products.Single().StockQuantity.Should().Be(131);
        db.StockMovements.Should().ContainSingle(x => x.MovementType == StockMovementType.Purchase && x.Quantity == 100 && x.ReferenceId == purchase.Id);
        db.SupplierTransactions.Sum(x => x.Debit - x.Credit).Should().Be(purchase.TotalAmount);
    }

    [Fact]
    public async Task Failed_purchase_does_not_change_stock()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, stock: 10);

        var act = () => PurchaseService(db).CreateAsync(PurchaseRequest(productId: 404));

        await act.Should().ThrowAsync<AppException>();
        db.Products.Single().StockQuantity.Should().Be(10);
        db.Purchases.Should().BeEmpty();
    }

    [Fact]
    public async Task Partial_and_full_payments_update_purchase_status()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db);
        var purchaseService = PurchaseService(db);
        var supplierService = SupplierService(db);
        var purchase = await purchaseService.CreateAsync(PurchaseRequest(quantity: 10, unitCost: 100));

        await supplierService.CreatePaymentAsync(1, new CreateSupplierPaymentRequest(purchase.Id, null, SupplierPaymentMethod.BankTransfer, 400, null, "Kısmi"));
        var partial = db.Purchases.Single();
        partial.RemainingAmount.Should().Be(600);
        partial.PaymentStatus.Should().Be(PurchasePaymentStatus.PartiallyPaid);

        await supplierService.CreatePaymentAsync(1, new CreateSupplierPaymentRequest(purchase.Id, null, SupplierPaymentMethod.BankTransfer, 600, null, "Tamam"));
        var paid = db.Purchases.Single();
        paid.RemainingAmount.Should().Be(0);
        paid.PaymentStatus.Should().Be(PurchasePaymentStatus.Paid);
    }

    [Fact]
    public async Task Supplier_payment_reduces_balance_and_cash_payment_creates_cash_out()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db);
        var purchase = await PurchaseService(db).CreateAsync(PurchaseRequest(quantity: 2, unitCost: 100));

        await SupplierService(db).CreatePaymentAsync(1, new CreateSupplierPaymentRequest(purchase.Id, null, SupplierPaymentMethod.Cash, 50, null, "Nakit"));

        db.SupplierTransactions.Sum(x => x.Debit - x.Credit).Should().Be(150);
        db.CashTransactions.Should().Contain(x => x.Type == CashTransactionType.CashOut && x.Amount == 50);
    }

    [Fact]
    public async Task Purchase_return_cannot_exceed_purchased_quantity()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db);
        var purchase = await PurchaseService(db).CreateAsync(PurchaseRequest(quantity: 5, unitCost: 10));

        var act = () => PurchaseService(db).CreateReturnAsync(purchase.Id, new CreatePurchaseReturnRequest("Fazla", null, [new CreatePurchaseReturnItemRequest(purchase.Items.Single().Id, 6)]));

        await act.Should().ThrowAsync<AppException>().WithMessage("Alınandan fazla iade yapılamaz.");
    }

    [Fact]
    public async Task Partial_purchase_return_decreases_stock_and_supplier_balance()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, stock: 10);
        var purchase = await PurchaseService(db).CreateAsync(PurchaseRequest(quantity: 5, unitCost: 10));

        await PurchaseService(db).CreateReturnAsync(purchase.Id, new CreatePurchaseReturnRequest("İade", null, [new CreatePurchaseReturnItemRequest(purchase.Items.Single().Id, 2)]));

        db.Products.Single().StockQuantity.Should().Be(13);
        db.StockMovements.Should().Contain(x => x.MovementType == StockMovementType.PurchaseReturn && x.Quantity == -2);
        db.SupplierTransactions.Sum(x => x.Debit - x.Credit).Should().Be(30);
    }

    [Fact]
    public async Task Same_purchase_item_can_be_returned_partially_multiple_times_but_not_over_total()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, stock: 10);
        var service = PurchaseService(db);
        var purchase = await service.CreateAsync(PurchaseRequest(quantity: 5, unitCost: 10));
        var itemId = purchase.Items.Single().Id;

        await service.CreateReturnAsync(purchase.Id, new CreatePurchaseReturnRequest("İlk", null, [new CreatePurchaseReturnItemRequest(itemId, 2)]));
        await service.CreateReturnAsync(purchase.Id, new CreatePurchaseReturnRequest("İkinci", null, [new CreatePurchaseReturnItemRequest(itemId, 2)]));
        var act = () => service.CreateReturnAsync(purchase.Id, new CreatePurchaseReturnRequest("Fazla", null, [new CreatePurchaseReturnItemRequest(itemId, 2)]));

        await act.Should().ThrowAsync<AppException>().WithMessage("Alınandan fazla iade yapılamaz.");
        db.PurchaseReturnItems.Sum(x => x.Quantity).Should().Be(4);
    }

    [Fact]
    public async Task Weighted_average_cost_and_sale_snapshot_are_preserved()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, stock: 100, purchasePrice: 20);

        await PurchaseService(db).CreateAsync(PurchaseRequest(quantity: 100, unitCost: 30));
        db.Products.Single().PurchasePrice.Should().Be(25);

        var sale = await new SaleService(db, db, new TestCurrentUser()).CreateAsync(new CreateSaleRequest(PaymentMethod.Card, 0, [new CreateSaleItemRequest(1, 1)]));
        sale.Items.Single().LineTotal.Should().Be(10);
        db.SaleItems.Single().CostPriceSnapshot.Should().Be(25);

        db.Products.Single().PurchasePrice = 40;
        await db.SaveChangesAsync();
        db.SaleItems.Single().CostPriceSnapshot.Should().Be(25);
    }

    private static PurchaseService PurchaseService(AppDbContext db)
    {
        return new PurchaseService(db, db, new TestCurrentUser(), SupplierService(db), new ProductCostService());
    }

    private static SupplierService SupplierService(AppDbContext db)
    {
        return new SupplierService(db, db, new TestCurrentUser());
    }

    private static CreatePurchaseRequest PurchaseRequest(int productId = 1, decimal quantity = 1, decimal unitCost = 10)
    {
        return new CreatePurchaseRequest(1, null, "F-1", null, 0, null, [new CreatePurchaseItemRequest(productId, quantity, unitCost, 0, 0)]);
    }

    private static async Task SeedBaseAsync(AppDbContext db, bool supplierActive = true, decimal stock = 0, decimal purchasePrice = 5)
    {
        await SeedUserAndCashAsync(db);
        db.Categories.Add(new Category { Name = "Kategori" });
        db.Products.Add(new Product { Name = "Ürün", Barcode = "B1", PurchasePrice = purchasePrice, SalePrice = 10, StockQuantity = stock, MinimumStockQuantity = 1, CategoryId = 1, IsActive = true });
        db.Suppliers.Add(new Supplier { Code = "SUP", Name = "Tedarikçi", IsActive = supplierActive });
        await db.SaveChangesAsync();
    }

    private static async Task SeedUserAndCashAsync(AppDbContext db)
    {
        db.Users.Add(new User { FullName = "Admin", Email = "admin@test", PasswordHash = "x", Role = UserRole.Admin, IsActive = true });
        db.CashRegisters.Add(new CashRegister { Name = "Kasa", IsActive = true });
        await db.SaveChangesAsync();
        db.CashSessions.Add(new CashSession { CashRegisterId = 1, UserId = 1, OpeningBalance = 1000, Status = CashSessionStatus.Open });
        await db.SaveChangesAsync();
    }
}
