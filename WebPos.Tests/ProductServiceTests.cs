using FluentAssertions;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;

namespace WebPos.Tests;

public sealed class ProductServiceTests
{
    [Fact]
    public async Task Cannot_create_product_with_duplicate_barcode()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        db.Categories.Add(new Category { Name = "İçecek" });
        db.Products.Add(new Product { Name = "Su", Barcode = "123", SalePrice = 10, CategoryId = 1 });
        await db.SaveChangesAsync();

        var service = new ProductService(db);
        var act = () => service.CreateAsync(new CreateProductRequest("Kola", "123", 5, 15, 10, 2, 1));

        await act.Should().ThrowAsync<AppException>().WithMessage("Barkod zaten kayıtlı.");
    }

    [Fact]
    public async Task Cannot_create_product_with_negative_price()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        db.Categories.Add(new Category { Name = "İçecek" });
        await db.SaveChangesAsync();

        var service = new ProductService(db);
        var act = () => service.CreateAsync(new CreateProductRequest("Kola", "123", -1, 15, 10, 2, 1));

        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
    }
}
