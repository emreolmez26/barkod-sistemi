using Microsoft.EntityFrameworkCore;
using WebPos.Application.Contracts;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Infrastructure.Persistence;

public sealed class DatabaseSeeder(AppDbContext db, IPasswordHasher passwordHasher)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);

        if (!await db.Categories.AnyAsync(cancellationToken))
        {
            db.Categories.AddRange(
                new Category { Name = "İçecek", IsActive = true },
                new Category { Name = "Atıştırmalık", IsActive = true },
                new Category { Name = "Temel Gıda", IsActive = true });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Products.AnyAsync(cancellationToken))
        {
            var beverage = await db.Categories.SingleAsync(x => x.Name == "İçecek", cancellationToken);
            var snack = await db.Categories.SingleAsync(x => x.Name == "Atıştırmalık", cancellationToken);
            var grocery = await db.Categories.SingleAsync(x => x.Name == "Temel Gıda", cancellationToken);

            db.Products.AddRange(
                new Product { Name = "1L Coca Cola", Barcode = "8690000000011", PurchasePrice = 20, SalePrice = 35, StockQuantity = 40, MinimumStockQuantity = 8, CategoryId = beverage.Id },
                new Product { Name = "Su 500ml", Barcode = "8690000000028", PurchasePrice = 4, SalePrice = 10, StockQuantity = 120, MinimumStockQuantity = 24, CategoryId = beverage.Id },
                new Product { Name = "Çikolata", Barcode = "8690000000035", PurchasePrice = 10, SalePrice = 18, StockQuantity = 55, MinimumStockQuantity = 10, CategoryId = snack.Id },
                new Product { Name = "Cips", Barcode = "8690000000042", PurchasePrice = 18, SalePrice = 30, StockQuantity = 36, MinimumStockQuantity = 8, CategoryId = snack.Id },
                new Product { Name = "Ekmek", Barcode = "8690000000059", PurchasePrice = 7, SalePrice = 12, StockQuantity = 25, MinimumStockQuantity = 10, CategoryId = grocery.Id });
            await db.SaveChangesAsync(cancellationToken);
        }

        await db.Products
            .Where(x => x.Unit == "")
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Unit, "Adet"), cancellationToken);

        var productsWithoutBarcodeRows = await db.Products
            .Where(x => x.Barcode != "" && !x.Barcodes.Any())
            .ToListAsync(cancellationToken);
        if (productsWithoutBarcodeRows.Count > 0)
        {
            db.ProductBarcodes.AddRange(productsWithoutBarcodeRows.Select(product => new ProductBarcode
            {
                ProductId = product.Id,
                Barcode = BarcodeNormalizer.Normalize(product.Barcode),
                BarcodeType = BarcodeType.Retail,
                UnitMultiplier = 1,
                IsPrimary = true,
                IsActive = true,
                Description = "Seeder legacy barcode sync",
                CreatedAt = DateTime.UtcNow
            }));
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Users.AnyAsync(cancellationToken))
        {
            db.Users.Add(new User
            {
                FullName = "Demo Admin",
                Email = "admin@webpos.local",
                PasswordHash = passwordHasher.Hash("Admin123!"),
                Role = UserRole.Admin,
                IsActive = true
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.CashRegisters.AnyAsync(cancellationToken))
        {
            db.CashRegisters.Add(new CashRegister { Name = "Ana Kasa", IsActive = true });
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
