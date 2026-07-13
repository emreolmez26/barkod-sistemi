using FluentAssertions;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;
using WebPos.Infrastructure.Persistence;

namespace WebPos.Tests;

public sealed class ProductImportServiceTests
{
    [Fact]
    public async Task Valid_import_row_creates_product_and_initial_stock_movement()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedCategoryAsync(db);

        var job = await ImportService(db).FinalizeAsync(Request("import-1", [Row("B1", "Ekmek", salePrice: 12, stock: 25)]));

        job.Status.Should().Be("Completed");
        job.SuccessfulRows.Should().Be(1);
        db.Products.Should().ContainSingle(x => x.Barcode == "B1" && x.StockQuantity == 25);
        db.StockMovements.Should().ContainSingle(x => x.MovementType == StockMovementType.Adjustment && x.Quantity == 25);
    }

    [Fact]
    public async Task Duplicate_barcode_skip_strategy_does_not_change_existing_product()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedProductAsync(db, salePrice: 10, stock: 5);

        var job = await ImportService(db).FinalizeAsync(Request(
            "import-skip",
            [Row("B1", "Yeni ad", purchasePrice: 7, salePrice: 20, stock: 50)],
            ProductImportDuplicateStrategy.Skip));

        job.SkippedRows.Should().Be(1);
        var product = db.Products.Single();
        product.Name.Should().Be("Urun");
        product.SalePrice.Should().Be(10);
        product.StockQuantity.Should().Be(5);
    }

    [Fact]
    public async Task Price_update_strategy_changes_only_prices()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedProductAsync(db, salePrice: 10, stock: 5);

        await ImportService(db).FinalizeAsync(Request(
            "import-price",
            [Row("B1", "Yeni ad", purchasePrice: 8, salePrice: 22, stock: 99)],
            ProductImportDuplicateStrategy.PriceUpdate));

        var product = db.Products.Single();
        product.PurchasePrice.Should().Be(8);
        product.SalePrice.Should().Be(22);
        product.Name.Should().Be("Urun");
        product.StockQuantity.Should().Be(5);
        db.StockMovements.Should().BeEmpty();
    }

    [Fact]
    public async Task Stock_update_strategy_creates_adjustment_movement()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedProductAsync(db, salePrice: 10, stock: 5);

        await ImportService(db).FinalizeAsync(Request(
            "import-stock",
            [Row("B1", "Urun", salePrice: 10, stock: 12)],
            ProductImportDuplicateStrategy.PriceAndStockUpdate));

        db.Products.Single().StockQuantity.Should().Be(12);
        db.StockMovements.Should().ContainSingle(x =>
            x.MovementType == StockMovementType.Adjustment &&
            x.PreviousStock == 5 &&
            x.NewStock == 12 &&
            x.Quantity == 7);
    }

    [Fact]
    public async Task Duplicate_barcode_inside_file_is_reported_as_failed_row()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedCategoryAsync(db);

        var job = await ImportService(db).FinalizeAsync(Request("import-file-duplicate", [
            Row("B1", "Ekmek", salePrice: 12, stock: 1),
            Row("B1", "Ekmek 2", salePrice: 13, stock: 1, rowNumber: 2)
        ]));

        job.Status.Should().Be("CompletedWithErrors");
        job.SuccessfulRows.Should().Be(1);
        job.FailedRows.Should().Be(1);
        job.Errors.Should().ContainSingle(x => x.ErrorCode == "DUPLICATE_IN_FILE" && x.RowNumber == 2);
        db.Products.Should().ContainSingle();
    }

    [Fact]
    public async Task Same_import_key_cannot_be_finalized_twice()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedCategoryAsync(db);

        await ImportService(db).FinalizeAsync(Request("same-import", [Row("B1", "Ekmek", salePrice: 12)]));
        var act = () => ImportService(db).FinalizeAsync(Request("same-import", [Row("B2", "Su", salePrice: 10)]));

        await act.Should().ThrowAsync<AppException>().Where(x => x.StatusCode == 409);
    }

    private static ProductImportService ImportService(AppDbContext db) => new(db, db, new TestCurrentUser());

    private static FinalizeProductImportRequest Request(
        string importKey,
        IReadOnlyList<ProductImportRowDto> rows,
        ProductImportDuplicateStrategy strategy = ProductImportDuplicateStrategy.Skip)
    {
        return new FinalizeProductImportRequest(importKey, "test.csv", strategy, rows);
    }

    private static ProductImportRowDto Row(
        string barcode,
        string name,
        decimal purchasePrice = 4,
        decimal salePrice = 10,
        decimal stock = 0,
        int rowNumber = 1)
    {
        return new ProductImportRowDto(rowNumber, null, barcode, name, null, "Kategori", purchasePrice, salePrice, stock, 1, "Adet", true);
    }

    private static async Task SeedProductAsync(AppDbContext db, decimal salePrice, decimal stock)
    {
        await SeedCategoryAsync(db);
        db.Products.Add(new Product
        {
            Name = "Urun",
            Barcode = "B1",
            PurchasePrice = 4,
            SalePrice = salePrice,
            StockQuantity = stock,
            MinimumStockQuantity = 1,
            CategoryId = 1,
            IsActive = true
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedCategoryAsync(AppDbContext db)
    {
        db.Categories.Add(new Category { Name = "Kategori", IsActive = true });
        await db.SaveChangesAsync();
    }
}
