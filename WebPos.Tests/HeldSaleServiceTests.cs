using FluentAssertions;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Tests;

public sealed class HeldSaleServiceTests
{
    [Fact]
    public async Task Held_sale_does_not_decrease_stock()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedProductAsync(db, stock: 5);

        var service = new HeldSaleService(db, new TestCurrentUser());
        await service.HoldAsync(new HoldSaleRequest("Müşteri dönecek", [new HoldSaleItemRequest(1, 3)]));

        db.Products.Single().StockQuantity.Should().Be(5);
        db.HeldSales.Should().ContainSingle();
        db.StockMovements.Should().BeEmpty();
    }

    [Fact]
    public async Task Recall_checks_current_stock()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedProductAsync(db, stock: 2);

        var service = new HeldSaleService(db, new TestCurrentUser());
        var held = await service.HoldAsync(new HoldSaleRequest(null, [new HoldSaleItemRequest(1, 2)]));
        db.Products.Single().StockQuantity = 1;
        await db.SaveChangesAsync();

        var act = () => service.RecallAsync(held.Id);

        await act.Should().ThrowAsync<AppException>().WithMessage("*yeterli stok yok*");
        db.HeldSales.Single().Status.Should().Be(HeldSaleStatus.Held);
    }

    private static async Task SeedProductAsync(WebPos.Infrastructure.Persistence.AppDbContext db, decimal stock)
    {
        db.Users.Add(new User { FullName = "Kasiyer", Email = Guid.NewGuid().ToString("N"), PasswordHash = "x", Role = UserRole.Cashier, IsActive = true });
        db.Categories.Add(new Category { Name = "Kategori" });
        db.Products.Add(new Product { Name = "Ürün", Barcode = Guid.NewGuid().ToString("N"), PurchasePrice = 5, SalePrice = 10, StockQuantity = stock, MinimumStockQuantity = 1, CategoryId = 1, IsActive = true });
        await db.SaveChangesAsync();
    }
}
