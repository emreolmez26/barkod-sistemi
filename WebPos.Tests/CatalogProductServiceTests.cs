using FluentAssertions;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;

namespace WebPos.Tests;

public sealed class CatalogProductServiceTests
{
    [Fact]
    public async Task Catalog_product_lookup_contains_identity_without_business_values()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        db.CatalogProducts.Add(new CatalogProduct
        {
            Barcode = "8690000000011",
            Name = "1L Coca Cola",
            Brand = "Coca Cola",
            DefaultCategoryName = "İçecek",
            Unit = "Adet",
            DataSource = "Seed",
            VerificationStatus = "Approved"
        });
        await db.SaveChangesAsync();

        var result = await new CatalogProductService(db).GetByBarcodeAsync("8690000000011");

        result.Name.Should().Be("1L Coca Cola");
        result.Brand.Should().Be("Coca Cola");
        typeof(CatalogProductDto).GetProperties().Select(x => x.Name).Should().NotContain(["PurchasePrice", "SalePrice", "StockQuantity", "MinimumStockQuantity"]);
    }

    [Fact]
    public async Task Product_created_from_catalog_keeps_price_and_stock_on_business_product()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        db.Categories.Add(new Category { Name = "İçecek", IsActive = true });
        db.CatalogProducts.Add(new CatalogProduct
        {
            Barcode = "8690000000011",
            Name = "1L Coca Cola",
            Brand = "Coca Cola",
            DefaultCategoryName = "İçecek",
            Unit = "Adet",
            DataSource = "Seed",
            VerificationStatus = "Approved"
        });
        await db.SaveChangesAsync();

        var product = await new ProductService(db).CreateAsync(new CreateProductRequest(
            "1L Coca Cola",
            "8690000000011",
            20,
            35,
            12,
            3,
            1,
            CatalogProductId: 1));

        product.CatalogProductId.Should().Be(1);
        product.Brand.Should().Be("Coca Cola");
        product.Unit.Should().Be("Adet");
        product.PurchasePrice.Should().Be(20);
        product.SalePrice.Should().Be(35);
        product.StockQuantity.Should().Be(12);
        db.CatalogProducts.Single().GetType().GetProperty("SalePrice").Should().BeNull();
    }
}
