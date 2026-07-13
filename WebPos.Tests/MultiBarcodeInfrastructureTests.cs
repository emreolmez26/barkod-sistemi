using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;
using WebPos.Infrastructure.Persistence;

namespace WebPos.Tests;

public sealed class MultiBarcodeInfrastructureTests
{
    [Fact]
    public async Task Migration_backfills_legacy_product_barcode_as_primary_retail()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        var migrator = db.Database.GetService<IMigrator>();
        await migrator.MigrateAsync("20260709094250_AddProductImportOnboarding");
        await db.Database.ExecuteSqlRawAsync("INSERT INTO Categories (Name, IsActive) VALUES ('Kategori', 1)");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Products
                (Name, Barcode, Brand, Unit, PurchasePrice, SalePrice, StockQuantity, MinimumStockQuantity, CategoryId, CatalogProductId, IsActive, CreatedAt, UpdatedAt)
            VALUES ('Su', ' 869 123 ', '', 'Adet', 1, 2, 10, 1, 1, NULL, 1, CURRENT_TIMESTAMP, NULL)
            """);

        await migrator.MigrateAsync();

        var barcode = await db.ProductBarcodes.SingleAsync();
        barcode.Barcode.Should().Be("869123");
        barcode.BarcodeType.Should().Be(BarcodeType.Retail);
        barcode.UnitMultiplier.Should().Be(1);
        barcode.IsPrimary.Should().BeTrue();
    }

    [Fact]
    public async Task Active_barcode_is_unique_and_only_one_primary_is_kept()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        var first = await CreateProductAsync(db, "Birinci");
        var second = await CreateProductAsync(db, "İkinci");
        var service = BarcodeService(db);

        var primary = await service.AddAsync(first.Id, new CreateProductBarcodeRequest(" B 1 ", BarcodeType.Retail, 8, true, null));
        var package = await service.AddAsync(first.Id, new CreateProductBarcodeRequest("P1", BarcodeType.Package, 24, true, null));
        var duplicate = () => service.AddAsync(second.Id, new CreateProductBarcodeRequest("B1", BarcodeType.Retail, 1, true, null));

        primary.UnitMultiplier.Should().Be(1);
        package.UnitMultiplier.Should().Be(24);
        db.ProductBarcodes.Count(x => x.ProductId == first.Id && x.IsPrimary && x.IsActive).Should().Be(1);
        await duplicate.Should().ThrowAsync<AppException>();
    }

    [Fact]
    public async Task Lookup_uses_active_product_barcode_and_returns_package_multiplier()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        var product = await CreateProductAsync(db, "Su");
        var service = BarcodeService(db);
        await service.AddAsync(product.Id, new CreateProductBarcodeRequest("TEKLI", BarcodeType.Retail, 1, true, null));
        var package = await service.AddAsync(product.Id, new CreateProductBarcodeRequest("KOLI24", BarcodeType.Package, 24, false, null));

        var result = await service.LookupAsync(" koli 24 ");

        result.ProductId.Should().Be(product.Id);
        result.BarcodeType.Should().Be(BarcodeType.Package);
        result.UnitMultiplier.Should().Be(24);
        await service.DeactivateAsync(product.Id, package.Id);
        var inactiveLookup = () => service.LookupAsync("KOLI24");
        await inactiveLookup.Should().ThrowAsync<AppException>();
    }

    [Fact]
    public async Task Package_scan_is_persisted_as_24_base_units_in_sale()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedUserAsync(db);
        var product = await CreateProductAsync(db, "Su", stock: 100);
        var barcodeService = BarcodeService(db);
        var package = await barcodeService.AddAsync(product.Id, new CreateProductBarcodeRequest("KOLI24", BarcodeType.Package, 24, false, null));
        var lookup = await barcodeService.LookupAsync(package.Barcode);

        await new SaleService(db, db, new TestCurrentUser()).CreateAsync(new CreateSaleRequest(
            PaymentMethod.Card, 0, [new CreateSaleItemRequest(product.Id, lookup.UnitMultiplier, lookup.Barcode, lookup.UnitMultiplier)]));

        var item = await db.SaleItems.SingleAsync();
        item.Quantity.Should().Be(24);
        item.ScannedBarcode.Should().Be("KOLI24");
        item.UnitMultiplier.Should().Be(24);
        (await db.Products.FindAsync(product.Id))!.StockQuantity.Should().Be(76);
    }

    [Fact]
    public async Task Purchase_package_quantity_is_converted_to_base_stock()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedUserAsync(db);
        db.Suppliers.Add(new Supplier { Code = "SUP", Name = "Tedarikçi", IsActive = true });
        await db.SaveChangesAsync();
        var product = await CreateProductAsync(db, "Su", stock: 10);
        var supplierService = new SupplierService(db, db, new TestCurrentUser());
        var service = new PurchaseService(db, db, new TestCurrentUser(), supplierService, new ProductCostService());

        await service.CreateAsync(new CreatePurchaseRequest(1, null, null, null, 0, null,
            [new CreatePurchaseItemRequest(product.Id, 10, 4, 0, 0, "KOLI24", 24)]));

        (await db.Products.FindAsync(product.Id))!.StockQuantity.Should().Be(250);
        var item = await db.PurchaseItems.SingleAsync();
        item.EnteredQuantity.Should().Be(10);
        item.Quantity.Should().Be(240);
        var movement = await db.StockMovements.SingleAsync(x => x.MovementType == StockMovementType.Purchase);
        movement.Quantity.Should().Be(240);
        movement.ScannedBarcode.Should().Be("KOLI24");
    }

    [Fact]
    public async Task Quick_create_and_internal_generator_create_product_barcode_and_audit()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        db.Categories.Add(new Category { Name = "Kategori", IsActive = true });
        await db.SaveChangesAsync();
        var audit = new AuditLogService(db);
        var generator = new BarcodeGenerationService(db, new BarcodeOptions { InternalPrefix = "290" });
        var barcodeService = new ProductBarcodeService(db, generator, audit);
        var productService = new ProductService(db, barcodeService, generator, audit);

        var product = await productService.QuickCreateFromBarcodeAsync(new QuickCreateProductFromBarcodeRequest("NEW1", "Ürün", 1, "Adet", 1, 2, 0, 1));
        var internalBarcode = await barcodeService.GenerateInternalAsync(product.Id);

        db.ProductBarcodes.Should().Contain(x => x.ProductId == product.Id && x.Barcode == "NEW1" && x.BarcodeType == BarcodeType.Retail && x.IsPrimary);
        internalBarcode.BarcodeType.Should().Be(BarcodeType.Internal);
        internalBarcode.Barcode.Should().StartWith("290").And.HaveLength(13);
        db.AuditLogs.Should().Contain(x => x.EventType == "ProductCreatedFromUnknownBarcode");
        db.AuditLogs.Should().Contain(x => x.EventType == "InternalBarcodeGenerated");
    }

    [Fact]
    public async Task Import_creates_primary_and_package_barcodes_and_rejects_duplicate()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedUserAsync(db);
        db.Categories.Add(new Category { Name = "Kategori", IsActive = true });
        await db.SaveChangesAsync();
        var service = new ProductImportService(db, db, new TestCurrentUser());
        var row = new ProductImportRowDto(2, null, "B1", "Su", null, "Kategori", 4, 10, 0, 1, "Adet", true, PackageBarcode: "P24", PackageMultiplier: 24);

        var result = await service.FinalizeAsync(new FinalizeProductImportRequest("multi-1", "test.csv", ProductImportDuplicateStrategy.Skip, [row]));

        result.SuccessfulRows.Should().Be(1);
        db.ProductBarcodes.Should().HaveCount(2);
        db.ProductBarcodes.Should().Contain(x => x.Barcode == "P24" && x.BarcodeType == BarcodeType.Package && x.UnitMultiplier == 24);

        var duplicateRows = new[]
        {
            row with { RowNumber = 2, Barcode = "B2", PackageBarcode = "SAME" },
            row with { RowNumber = 3, Barcode = "B3", PackageBarcode = "SAME" }
        };
        var duplicateResult = await service.FinalizeAsync(new FinalizeProductImportRequest("multi-2", "dup.csv", ProductImportDuplicateStrategy.Skip, duplicateRows));
        duplicateResult.FailedRows.Should().BeGreaterThan(0);
    }

    [Fact]
    public void Barcode_permissions_allow_manager_but_not_cashier()
    {
        BarcodePermissions.IsAllowed(UserRole.Manager, BarcodePermissions.CanPrintBarcodeLabels).Should().BeTrue();
        BarcodePermissions.IsAllowed(UserRole.Manager, BarcodePermissions.CanCreateProductFromUnknownBarcode).Should().BeTrue();
        BarcodePermissions.IsAllowed(UserRole.Cashier, BarcodePermissions.CanCreateProductFromUnknownBarcode).Should().BeFalse();
        BarcodePermissions.IsAllowed(UserRole.Cashier, BarcodePermissions.CanManageProductBarcodes).Should().BeFalse();
    }

    [Fact]
    public async Task Mobile_package_scan_keeps_multiplier_and_base_quantity()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedUserAsync(db);
        var service = new ProductOnboardingService(db, new TestCurrentUser());
        var session = await service.CreateSessionAsync(new CreateProductOnboardingSessionRequest("Mobil sayım"));

        var entry = await service.AddEntryAsync(session.Id, new AddProductOnboardingEntryRequest(null, "KOLI24", 48, 10, 24, "Package"));

        entry.Quantity.Should().Be(48);
        entry.UnitMultiplier.Should().Be(24);
        entry.BarcodeType.Should().Be("Package");
    }

    private static ProductBarcodeService BarcodeService(AppDbContext db) =>
        new(db, new BarcodeGenerationService(db, new BarcodeOptions()), new AuditLogService(db));

    private static async Task<ProductDto> CreateProductAsync(AppDbContext db, string name, decimal stock = 10)
    {
        if (!await db.Categories.AnyAsync())
        {
            db.Categories.Add(new Category { Name = "Kategori", IsActive = true });
            await db.SaveChangesAsync();
        }
        return await new ProductService(db).CreateAsync(new CreateProductRequest(name, string.Empty, 1, 2, stock, 1, 1));
    }

    private static async Task SeedUserAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync()) return;
        db.Users.Add(new User { FullName = "Admin", Email = "admin@test", PasswordHash = "x", Role = UserRole.Admin, IsActive = true });
        await db.SaveChangesAsync();
    }
}
