using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Tests;

public sealed class MobileOperationsTests
{
    [Fact]
    public void Mobile_permissions_hide_manager_operations_from_cashier()
    {
        MobilePermissions.IsAllowed(UserRole.Admin, MobilePermissions.CanUseMobileWaste).Should().BeTrue();
        MobilePermissions.IsAllowed(UserRole.Manager, MobilePermissions.CanUseMobilePurchaseReceiving).Should().BeTrue();
        MobilePermissions.IsAllowed(UserRole.Cashier, MobilePermissions.CanUseMobileApp).Should().BeTrue();
        MobilePermissions.IsAllowed(UserRole.Cashier, MobilePermissions.CanUseMobileCustomerCollection).Should().BeTrue();
        MobilePermissions.IsAllowed(UserRole.Cashier, MobilePermissions.CanUseMobileWaste).Should().BeFalse();
        MobilePermissions.IsAllowed(UserRole.Cashier, MobilePermissions.CanUseMobileStockCount).Should().BeFalse();
    }

    [Fact]
    public async Task Mobile_stock_count_updates_item_but_not_stock_until_completed()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        var product = await SeedProductAsync(db, 10, "KOLI24", BarcodeType.Package, 24);
        var service = new StockCountService(db, db, new TestCurrentUser(), new AuditLogService(db, new TestCurrentUser()));
        var count = await service.CreateAsync(new CreateStockCountRequest("Mobil Sayım"));

        var first = await service.CountByBarcodeAsync(count.Id, new CountStockByBarcodeRequest("KOLI24", 2));
        var updated = await service.CountByBarcodeAsync(count.Id, new CountStockByBarcodeRequest("KOLI24", 3));

        first.CountedQuantity.Should().Be(48);
        updated.CountedQuantity.Should().Be(72);
        updated.UnitMultiplier.Should().Be(24);
        db.StockCountItems.Should().ContainSingle();
        (await db.Products.FindAsync(product.Id))!.StockQuantity.Should().Be(10);
        db.StockMovements.Should().BeEmpty();

        await service.CompleteAsync(count.Id);

        (await db.Products.FindAsync(product.Id))!.StockQuantity.Should().Be(72);
        db.StockMovements.Should().ContainSingle(x => x.MovementType == StockMovementType.Adjustment && x.Quantity == 62);
        db.AuditLogs.Should().Contain(x => x.EventType == "StockCountCompleted");
    }

    [Fact]
    public async Task Mobile_waste_uses_package_multiplier_and_creates_movement_and_audit()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        var product = await SeedProductAsync(db, 100, "KOLI24", BarcodeType.Package, 24);
        var service = new WasteService(db, db, new TestCurrentUser(), new AuditLogService(db, new TestCurrentUser()));

        var result = await service.CreateAsync(new CreateWasteRequest("KOLI24", 2, WasteReason.Expired, "SKT"));

        result.Quantity.Should().Be(48);
        result.UnitMultiplier.Should().Be(24);
        (await db.Products.FindAsync(product.Id))!.StockQuantity.Should().Be(52);
        db.WasteRecords.Should().ContainSingle(x => x.ProductId == product.Id && x.Quantity == 48);
        db.StockMovements.Should().ContainSingle(x => x.MovementType == StockMovementType.Waste && x.Quantity == -48 && x.NewStock == 52);
        db.AuditLogs.Should().ContainSingle(x => x.EventType == "WasteRecorded");
    }

    [Fact]
    public async Task Onboarding_duplicate_barcode_updates_single_session_entry()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedUserAsync(db);
        var service = new ProductOnboardingService(db, new TestCurrentUser());
        var session = await service.CreateSessionAsync(new CreateProductOnboardingSessionRequest("Mobil Raf"));

        await service.AddEntryAsync(session.Id, new AddProductOnboardingEntryRequest(null, "ABC", 2, 10));
        var result = await service.AddEntryAsync(session.Id, new AddProductOnboardingEntryRequest(null, "ABC", 3, 10));

        db.ProductOnboardingEntries.Should().ContainSingle();
        result.Quantity.Should().Be(5);
    }

    [Fact]
    public async Task Barcode_lookup_for_mobile_does_not_change_stock_before_purchase_completion()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        var product = await SeedProductAsync(db, 10, "MALKABUL", BarcodeType.Retail, 1);
        var barcodeService = new ProductBarcodeService(db, new BarcodeGenerationService(db, new BarcodeOptions()), new AuditLogService(db));

        var lookup = await barcodeService.LookupAsync("MALKABUL");

        lookup.ProductId.Should().Be(product.Id);
        (await db.Products.FindAsync(product.Id))!.StockQuantity.Should().Be(10);
        db.PurchaseItems.Should().BeEmpty();
        db.StockMovements.Should().BeEmpty();
    }

    private static async Task<Product> SeedProductAsync(WebPos.Infrastructure.Persistence.AppDbContext db, decimal stock, string barcode, BarcodeType barcodeType, decimal multiplier)
    {
        await SeedUserAsync(db);
        var category = new Category { Name = $"Kategori-{Guid.NewGuid():N}", IsActive = true };
        var product = new Product { Name = "Mobil Ürün", Barcode = barcode, Category = category, Unit = "Adet", PurchasePrice = 2, SalePrice = 5, StockQuantity = stock, MinimumStockQuantity = 1, IsActive = true };
        product.Barcodes.Add(new ProductBarcode { Barcode = barcode, BarcodeType = barcodeType, UnitMultiplier = multiplier, IsPrimary = true, IsActive = true });
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    private static async Task SeedUserAsync(WebPos.Infrastructure.Persistence.AppDbContext db)
    {
        if (await db.Users.AnyAsync()) return;
        db.Users.Add(new User { FullName = "Admin", Email = "mobile@test", PasswordHash = "x", Role = UserRole.Admin, IsActive = true });
        await db.SaveChangesAsync();
    }
}
