using FluentAssertions;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Infrastructure.Persistence;

namespace WebPos.Tests;

public sealed class BarcodeOnboardingTests
{
    [Fact]
    public async Task Same_barcode_cannot_be_assigned_to_two_products()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedCategoryAsync(db);

        var service = new ProductService(db);
        await service.CreateAsync(Product("B1", "Ekmek"));
        var act = () => service.CreateAsync(Product("B1", "Su"));

        await act.Should().ThrowAsync<AppException>().WithMessage("Barkod zaten kay*");
    }

    [Fact]
    public async Task Internal_barcode_generation_returns_available_ean13_with_private_prefix()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedCategoryAsync(db);

        var barcode = await new ProductService(db).GenerateInternalBarcodeAsync();

        barcode.Should().StartWith("290");
        barcode.Should().HaveLength(13);
        barcode.All(char.IsDigit).Should().BeTrue();
        db.Products.Should().NotContain(x => x.Barcode == barcode);
    }

    [Fact]
    public async Task Mobile_onboarding_same_barcode_updates_existing_entry_quantity()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        var service = new ProductOnboardingService(db, new TestCurrentUser());
        var session = await service.CreateSessionAsync(new CreateProductOnboardingSessionRequest("Icecek Rafi"));

        await service.AddEntryAsync(session.Id, new AddProductOnboardingEntryRequest(null, "B1", 12, 20));
        var entry = await service.AddEntryAsync(session.Id, new AddProductOnboardingEntryRequest(null, "B1", 24, 22));

        db.ProductOnboardingEntries.Should().ContainSingle();
        entry.Quantity.Should().Be(36);
        entry.SalePrice.Should().Be(22);
    }

    private static CreateProductRequest Product(string barcode, string name)
    {
        return new CreateProductRequest(name, barcode, 4, 10, 5, 1, 1);
    }

    private static async Task SeedCategoryAsync(AppDbContext db)
    {
        db.Categories.Add(new Category { Name = "Kategori", IsActive = true });
        await db.SaveChangesAsync();
    }
}
