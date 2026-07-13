using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;
using WebPos.Infrastructure.Persistence;

namespace WebPos.Tests;

public sealed class TechnicalHardeningTests
{
    [Fact]
    public async Task Same_sale_idempotency_key_creates_single_sale()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedPosAsync(db, stock: 5);

        var saleService = new SaleService(db, db, new TestCurrentUser());
        var idempotency = new IdempotencyService(db, new TestCurrentUser());
        var request = new CreateSaleRequest(PaymentMethod.Card, 0, [new CreateSaleItemRequest(1, 1)]);

        var first = await idempotency.ExecuteAsync("Sale.Create", "same-sale-key", () => saleService.CreateAsync(request), x => x.Id);
        var second = await idempotency.ExecuteAsync("Sale.Create", "same-sale-key", () => saleService.CreateAsync(request), x => x.Id);

        second.Id.Should().Be(first.Id);
        db.Sales.Should().ContainSingle();
        db.Products.Single().StockQuantity.Should().Be(4);
    }

    [Fact]
    public async Task Concurrent_sales_cannot_oversell_single_stock_item()
    {
        var connectionString = $"Data Source=file:{Guid.NewGuid():N}?mode=memory&cache=shared";
        await using var anchor = new SqliteConnection(connectionString);
        await anchor.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options;
        await using (var setup = new AppDbContext(options))
        {
            await setup.Database.EnsureCreatedAsync();
            await SeedPosAsync(setup, stock: 1);
        }

        async Task<bool> TrySellAsync()
        {
            await using var db = new AppDbContext(options);
            var service = new SaleService(db, db, new TestCurrentUser());
            try
            {
                await service.CreateAsync(new CreateSaleRequest(PaymentMethod.Card, 0, [new CreateSaleItemRequest(1, 1)]));
                return true;
            }
            catch (AppException ex) when (ex.StatusCode == 409 || ex.Message.Contains("stok", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        var results = await Task.WhenAll(TrySellAsync(), TrySellAsync());

        results.Count(x => x).Should().Be(1);
        await using var verify = new AppDbContext(options);
        (await verify.Products.SingleAsync()).StockQuantity.Should().Be(0);
        (await verify.Sales.CountAsync()).Should().Be(1);
    }

    private static async Task SeedPosAsync(AppDbContext db, decimal stock)
    {
        db.Users.Add(new User { FullName = "Kasiyer", Email = $"cashier-{Guid.NewGuid():N}@test", PasswordHash = "x", Role = UserRole.Cashier, IsActive = true });
        db.Categories.Add(new Category { Name = "Kategori" });
        await db.SaveChangesAsync();

        db.Products.Add(new Product
        {
            Name = "Ürün",
            Barcode = Guid.NewGuid().ToString("N"),
            PurchasePrice = 5,
            SalePrice = 10,
            StockQuantity = stock,
            MinimumStockQuantity = 1,
            CategoryId = 1,
            IsActive = true
        });
        await db.SaveChangesAsync();
    }
}
