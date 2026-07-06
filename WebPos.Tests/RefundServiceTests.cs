using FluentAssertions;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Tests;

public sealed class RefundServiceTests
{
    [Fact]
    public async Task Cannot_refund_more_than_sold()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        var sale = await CreateSaleAsync(db, stock: 10, quantity: 2);
        var service = new RefundService(db, db, new TestCurrentUser());

        var act = () => service.CreateAsync(sale.Id, new CreateRefundRequest("Fazla iade", PaymentMethod.Cash, [
            new CreateRefundItemRequest(sale.Items.Single().Id, 3, true)
        ]));

        await act.Should().ThrowAsync<AppException>();
    }

    [Fact]
    public async Task Partial_refund_creates_refund_record()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        var sale = await CreateSaleAsync(db, stock: 10, quantity: 3, salePrice: 15);
        var service = new RefundService(db, db, new TestCurrentUser());

        var refund = await service.CreateAsync(sale.Id, new CreateRefundRequest("Müşteri iadesi", PaymentMethod.Cash, [
            new CreateRefundItemRequest(sale.Items.Single().Id, 1, true)
        ]));

        refund.TotalAmount.Should().Be(15);
        db.Refunds.Should().ContainSingle();
        db.RefundItems.Should().ContainSingle(x => x.Quantity == 1);
        db.Sales.Single(x => x.Id == sale.Id).Status.Should().Be(SaleStatus.Completed);
    }

    [Fact]
    public async Task Refund_returns_stock_when_requested()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        var sale = await CreateSaleAsync(db, stock: 10, quantity: 2);
        var service = new RefundService(db, db, new TestCurrentUser());

        await service.CreateAsync(sale.Id, new CreateRefundRequest("Stoğa dön", PaymentMethod.Cash, [
            new CreateRefundItemRequest(sale.Items.Single().Id, 1, true)
        ]));

        db.Products.Single().StockQuantity.Should().Be(9);
        db.StockMovements.Should().Contain(x => x.MovementType == StockMovementType.Refund && x.Quantity == 1);
    }

    [Fact]
    public async Task Refund_does_not_change_stock_when_return_to_stock_false()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        var sale = await CreateSaleAsync(db, stock: 10, quantity: 2);
        var service = new RefundService(db, db, new TestCurrentUser());

        await service.CreateAsync(sale.Id, new CreateRefundRequest("Kullanılmış ürün", PaymentMethod.Card, [
            new CreateRefundItemRequest(sale.Items.Single().Id, 1, false)
        ]));

        db.Products.Single().StockQuantity.Should().Be(8);
        db.StockMovements.Count(x => x.MovementType == StockMovementType.Refund).Should().Be(0);
    }

    [Fact]
    public async Task Failed_refund_rolls_back_stock_change()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        var sale = await CreateSaleAsync(db, stock: 10, quantity: 2);
        var service = new RefundService(db, db, new TestCurrentUser());

        var act = () => service.CreateAsync(sale.Id, new CreateRefundRequest("Hatalı", PaymentMethod.Cash, [
            new CreateRefundItemRequest(sale.Items.Single().Id, 1, true),
            new CreateRefundItemRequest(999, 1, true)
        ]));

        await act.Should().ThrowAsync<AppException>();
        db.Products.Single().StockQuantity.Should().Be(8);
        db.Refunds.Should().BeEmpty();
    }

    private static async Task<Sale> CreateSaleAsync(WebPos.Infrastructure.Persistence.AppDbContext db, decimal stock, decimal quantity, decimal salePrice = 10)
    {
        db.Users.Add(new User { FullName = "Kasiyer", Email = "cashier-refund@test", PasswordHash = "x", Role = UserRole.Cashier, IsActive = true });
        db.CashRegisters.Add(new CashRegister { Name = "Test Kasa", IsActive = true });
        db.Categories.Add(new Category { Name = "Kategori" });
        db.Products.Add(new Product { Name = "Ürün", Barcode = Guid.NewGuid().ToString("N"), PurchasePrice = 5, SalePrice = salePrice, StockQuantity = stock, MinimumStockQuantity = 1, CategoryId = 1, IsActive = true });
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

        var saleService = new SaleService(db, db, new TestCurrentUser());
        await saleService.CreateAsync(new CreateSaleRequest(PaymentMethod.Cash, 0, [new CreateSaleItemRequest(1, quantity)]));
        return db.Sales.IncludeForTest().Single();
    }
}

internal static class RefundTestExtensions
{
    public static IQueryable<Sale> IncludeForTest(this IQueryable<Sale> query)
    {
        return Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.Include(query, x => x.Items);
    }
}
