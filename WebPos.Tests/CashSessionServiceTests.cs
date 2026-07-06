using FluentAssertions;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Tests;

public sealed class CashSessionServiceTests
{
    [Fact]
    public async Task Cash_sale_creates_cash_transaction()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedSaleDataAsync(db, stock: 10, salePrice: 20);

        var saleService = new SaleService(db, db, new TestCurrentUser());
        await saleService.CreateAsync(new CreateSaleRequest(PaymentMethod.Cash, 0, [new CreateSaleItemRequest(1, 2)]));

        db.CashTransactions.Should().ContainSingle(x => x.Type == CashTransactionType.CashSale && x.Amount == 40);
    }

    [Fact]
    public async Task Cash_refund_creates_cash_transaction()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedSaleDataAsync(db, stock: 10, salePrice: 20);

        var saleService = new SaleService(db, db, new TestCurrentUser());
        await saleService.CreateAsync(new CreateSaleRequest(PaymentMethod.Cash, 0, [new CreateSaleItemRequest(1, 2)]));
        var sale = db.Sales.IncludeForTest().Single();

        var refundService = new RefundService(db, db, new TestCurrentUser());
        await refundService.CreateAsync(sale.Id, new CreateRefundRequest("İade", PaymentMethod.Cash, [new CreateRefundItemRequest(sale.Items.Single().Id, 1, true)]));

        db.CashTransactions.Should().Contain(x => x.Type == CashTransactionType.CashRefund && x.Amount == 20);
    }

    [Fact]
    public async Task Expected_cash_is_calculated_correctly()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedSessionAsync(db, openingBalance: 100);
        var service = new CashSessionService(db, new TestCurrentUser());

        await service.CashInAsync(new CashMovementRequest(50, "Bozuk para"));
        await service.CashOutAsync(new CashMovementRequest(20, "Masraf"));

        db.CashTransactions.Add(new CashTransaction { CashSessionId = 1, Type = CashTransactionType.CashSale, Amount = 80, Description = "Satış", UserId = 1 });
        db.CashTransactions.Add(new CashTransaction { CashSessionId = 1, Type = CashTransactionType.CashRefund, Amount = 10, Description = "İade", UserId = 1 });
        await db.SaveChangesAsync();

        var active = await service.GetActiveAsync();
        active!.ExpectedCash.Should().Be(200);
    }

    [Fact]
    public async Task Difference_is_calculated_on_close()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedSessionAsync(db, openingBalance: 100);
        var service = new CashSessionService(db, new TestCurrentUser());

        await service.CashInAsync(new CashMovementRequest(25, "Ek"));
        var closed = await service.CloseAsync(new CloseCashSessionRequest(120));

        closed.ExpectedCash.Should().Be(125);
        closed.Difference.Should().Be(-5);
        closed.Status.Should().Be(CashSessionStatus.Closed);
    }

    private static async Task SeedSaleDataAsync(WebPos.Infrastructure.Persistence.AppDbContext db, decimal stock, decimal salePrice)
    {
        await SeedSessionAsync(db, openingBalance: 100);
        db.Categories.Add(new Category { Name = "Kategori" });
        db.Products.Add(new Product { Name = "Ürün", Barcode = "CASH1", PurchasePrice = 5, SalePrice = salePrice, StockQuantity = stock, MinimumStockQuantity = 1, CategoryId = 1, IsActive = true });
        await db.SaveChangesAsync();
    }

    private static async Task SeedSessionAsync(WebPos.Infrastructure.Persistence.AppDbContext db, decimal openingBalance)
    {
        db.Users.Add(new User { FullName = "Kasiyer", Email = Guid.NewGuid().ToString("N"), PasswordHash = "x", Role = UserRole.Cashier, IsActive = true });
        db.CashRegisters.Add(new CashRegister { Name = "Test Kasa", IsActive = true });
        await db.SaveChangesAsync();
        db.CashSessions.Add(new CashSession
        {
            CashRegisterId = 1,
            UserId = 1,
            OpeningBalance = openingBalance,
            OpenedAt = DateTime.UtcNow,
            Status = CashSessionStatus.Open
        });
        await db.SaveChangesAsync();
    }
}
