using FluentAssertions;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Tests;

public sealed class SaleServiceTests
{
    [Fact]
    public async Task Cannot_sell_missing_product()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedCashierAsync(db);

        var service = new SaleService(db, db, new TestCurrentUser());
        var act = () => service.CreateAsync(new CreateSaleRequest(PaymentMethod.Cash, 0, [new CreateSaleItemRequest(404, 1)]));

        await act.Should().ThrowAsync<AppException>().WithMessage("Olmayan ürün satılamaz.");
    }

    [Fact]
    public async Task Cannot_sell_more_than_stock()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedProductAsync(db, stock: 1);

        var service = new SaleService(db, db, new TestCurrentUser());
        var act = () => service.CreateAsync(new CreateSaleRequest(PaymentMethod.Cash, 0, [new CreateSaleItemRequest(1, 2)]));

        await act.Should().ThrowAsync<AppException>().WithMessage("Yeterli stok bulunmamaktadır.");
        db.Products.Single().StockQuantity.Should().Be(1);
    }

    [Fact]
    public async Task Sale_decreases_stock_and_calculates_total()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedProductAsync(db, stock: 10, salePrice: 12);

        var service = new SaleService(db, db, new TestCurrentUser());
        var sale = await service.CreateAsync(new CreateSaleRequest(PaymentMethod.Card, 2, [new CreateSaleItemRequest(1, 3)]));

        sale.Subtotal.Should().Be(36);
        sale.TotalAmount.Should().Be(34);
        db.Products.Single().StockQuantity.Should().Be(7);
        db.StockMovements.Should().ContainSingle();
        db.Payments.Should().ContainSingle(x => x.Amount == 34);
    }

    [Fact]
    public async Task Duplicate_product_ids_are_grouped()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedProductAsync(db, stock: 10, salePrice: 5);

        var service = new SaleService(db, db, new TestCurrentUser());
        var sale = await service.CreateAsync(new CreateSaleRequest(PaymentMethod.Cash, 0, [
            new CreateSaleItemRequest(1, 2),
            new CreateSaleItemRequest(1, 3)
        ]));

        sale.Items.Should().ContainSingle();
        sale.Items.Single().Quantity.Should().Be(5);
        sale.TotalAmount.Should().Be(25);
        db.Products.Single().StockQuantity.Should().Be(5);
    }

    [Fact]
    public async Task Failed_sale_does_not_change_stock()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedProductAsync(db, stock: 3, salePrice: 5);

        var service = new SaleService(db, db, new TestCurrentUser());
        var act = () => service.CreateAsync(new CreateSaleRequest(PaymentMethod.Cash, 0, [
            new CreateSaleItemRequest(1, 1),
            new CreateSaleItemRequest(999, 1)
        ]));

        await act.Should().ThrowAsync<AppException>();
        db.Products.Single().StockQuantity.Should().Be(3);
        db.Sales.Should().BeEmpty();
    }

    [Fact]
    public async Task Split_payment_total_must_match_sale_total()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedProductAsync(db, stock: 10, salePrice: 10);

        var service = new SaleService(db, db, new TestCurrentUser());
        var act = () => service.CreateAsync(new CreateSaleRequest(PaymentMethod.Split, 0, [new CreateSaleItemRequest(1, 2)], [
            new CreateSalePaymentRequest(PaymentMethod.Cash, 5),
            new CreateSalePaymentRequest(PaymentMethod.Card, 10)
        ]));

        await act.Should().ThrowAsync<AppException>().WithMessage("Ödeme toplamı satış toplamına eşit olmalıdır.");
    }

    [Fact]
    public async Task Successful_split_payment_creates_multiple_payment_records()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedProductAsync(db, stock: 10, salePrice: 10);

        var service = new SaleService(db, db, new TestCurrentUser());
        var sale = await service.CreateAsync(new CreateSaleRequest(PaymentMethod.Split, 0, [new CreateSaleItemRequest(1, 2)], [
            new CreateSalePaymentRequest(PaymentMethod.Cash, 5),
            new CreateSalePaymentRequest(PaymentMethod.Card, 15)
        ]));

        sale.PaymentMethod.Should().Be(PaymentMethod.Split);
        db.Payments.Should().HaveCount(2);
        db.CashTransactions.Should().Contain(x => x.Type == CashTransactionType.CashSale && x.Amount == 5);
    }

    private static async Task SeedProductAsync(WebPos.Infrastructure.Persistence.AppDbContext db, decimal stock, decimal salePrice = 10)
    {
        await SeedCashierAsync(db);
        db.Categories.Add(new Category { Name = "Kategori" });
        db.Products.Add(new Product { Name = "Ürün", Barcode = "B1", PurchasePrice = 5, SalePrice = salePrice, StockQuantity = stock, MinimumStockQuantity = 1, CategoryId = 1, IsActive = true });
        await db.SaveChangesAsync();
    }

    private static async Task SeedCashierAsync(WebPos.Infrastructure.Persistence.AppDbContext db)
    {
        db.Users.Add(new User { FullName = "Kasiyer", Email = "cashier@test", PasswordHash = "x", Role = UserRole.Cashier, IsActive = true });
        db.CashRegisters.Add(new CashRegister { Name = "Test Kasa", IsActive = true });
        await db.SaveChangesAsync();
        db.CashSessions.Add(new CashSession
        {
            CashRegisterId = 1,
            UserId = 1,
            OpeningBalance = 100,
            OpenedAt = DateTime.UtcNow,
            Status = CashSessionStatus.Open
        });
        await db.SaveChangesAsync();
    }
}
