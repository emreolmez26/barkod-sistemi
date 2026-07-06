using FluentAssertions;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Tests;

public sealed class ReportServiceTests
{
    [Fact]
    public async Task Daily_report_returns_correct_totals()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        db.Users.Add(new User { FullName = "Kasiyer", Email = "cashier@test", PasswordHash = "x", Role = UserRole.Cashier });
        db.Categories.Add(new Category { Name = "Kategori" });
        db.Products.AddRange(
            new Product { Name = "Su", Barcode = "P1", SalePrice = 20, CategoryId = 1 },
            new Product { Name = "Ekmek", Barcode = "P2", SalePrice = 20, CategoryId = 1 });
        await db.SaveChangesAsync();
        db.Sales.Add(new Sale
        {
            SaleNumber = "S1",
            SaleDate = DateTime.Today.AddHours(10),
            PaymentMethod = PaymentMethod.Cash,
            Status = SaleStatus.Completed,
            Subtotal = 40,
            TotalAmount = 35,
            UserId = 1,
            Items = [new SaleItem { ProductId = 1, ProductNameSnapshot = "Su", Quantity = 2, UnitPrice = 20, LineTotal = 40 }]
        });
        db.Sales.Add(new Sale
        {
            SaleNumber = "S2",
            SaleDate = DateTime.Today.AddHours(11),
            PaymentMethod = PaymentMethod.Card,
            Status = SaleStatus.Completed,
            Subtotal = 20,
            TotalAmount = 20,
            UserId = 1,
            Items = [new SaleItem { ProductId = 2, ProductNameSnapshot = "Ekmek", Quantity = 1, UnitPrice = 20, LineTotal = 20 }]
        });
        await db.SaveChangesAsync();

        var service = new ReportService(db);
        DailyReportDto report = await service.DailyAsync(DateTime.Today);

        report.SaleCount.Should().Be(2);
        report.TotalRevenue.Should().Be(55);
        report.CashTotal.Should().Be(35);
        report.CardTotal.Should().Be(20);
        report.AverageBasket.Should().Be(27.5m);
        report.TotalProductsSold.Should().Be(3);
    }
}
