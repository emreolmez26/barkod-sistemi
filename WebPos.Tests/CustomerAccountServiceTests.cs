using FluentAssertions;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;
using WebPos.Infrastructure.Persistence;

namespace WebPos.Tests;

public sealed class CustomerAccountServiceTests
{
    [Fact]
    public async Task Customer_can_be_created()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedUserCashAndProductAsync(db);

        var customer = await CustomerService(db).CreateAsync(new CreateCustomerRequest("C-1", "Mehmet Yılmaz", CustomerType.Individual, "555", null, null, null, null, null, 1000));

        customer.Name.Should().Be("Mehmet Yılmaz");
        customer.CurrentBalance.Should().Be(0);
    }

    [Fact]
    public async Task Cannot_create_credit_sale_with_passive_customer()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, customerActive: false);

        var act = () => SaleService(db).CreateAsync(CreditSaleRequest(customerId: 1, amount: 10));

        await act.Should().ThrowAsync<AppException>().WithMessage("Aktif müşteri bulunamadı.");
    }

    [Fact]
    public async Task Credit_sale_increases_customer_balance_and_does_not_create_cash_transaction()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db);

        await SaleService(db).CreateAsync(CreditSaleRequest(customerId: 1, amount: 10));

        db.CustomerTransactions.Should().ContainSingle(x => x.TransactionType == CustomerTransactionType.CreditSale && x.Debit == 10);
        db.CashTransactions.Should().BeEmpty();
    }

    [Fact]
    public async Task Cash_sale_does_not_increase_customer_balance()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db);

        await SaleService(db).CreateAsync(new CreateSaleRequest(PaymentMethod.Cash, 0, [new CreateSaleItemRequest(1, 1)]));

        db.CustomerTransactions.Should().BeEmpty();
        db.CashTransactions.Should().ContainSingle(x => x.Type == CashTransactionType.CashSale && x.Amount == 10);
    }

    [Fact]
    public async Task Split_cash_card_and_credit_are_distributed_correctly()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, salePrice: 100);

        await SaleService(db).CreateAsync(new CreateSaleRequest(PaymentMethod.Split, 0, [new CreateSaleItemRequest(1, 10)], [
            new CreateSalePaymentRequest(PaymentMethod.Cash, 500),
            new CreateSalePaymentRequest(PaymentMethod.Card, 300),
            new CreateSalePaymentRequest(PaymentMethod.OnAccount, 200)
        ], CustomerId: 1));

        db.CustomerTransactions.Sum(x => x.Debit - x.Credit).Should().Be(200);
        db.CashTransactions.Should().ContainSingle(x => x.Type == CashTransactionType.CashSale && x.Amount == 500);
        db.Payments.Should().HaveCount(3);
    }

    [Fact]
    public async Task Credit_limit_cannot_be_exceeded_but_null_limit_allows_credit_sale()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, creditLimit: 50, salePrice: 100);

        var act = () => SaleService(db).CreateAsync(CreditSaleRequest(customerId: 1, amount: 100));
        await act.Should().ThrowAsync<AppException>().WithMessage("Müşteri kredi limiti yetersiz.*");

        db.Customers.Single().CreditLimit = null;
        await db.SaveChangesAsync();
        await SaleService(db).CreateAsync(CreditSaleRequest(customerId: 1, amount: 100));
        db.CustomerTransactions.Sum(x => x.Debit - x.Credit).Should().Be(100);
    }

    [Fact]
    public async Task Partial_and_full_collections_reduce_balance()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, salePrice: 100);
        await SaleService(db).CreateAsync(CreditSaleRequest(customerId: 1, amount: 100));

        await CustomerService(db).CreateCollectionAsync(1, new CreateCustomerCollectionRequest(null, CustomerCollectionMethod.BankTransfer, 40, null, "Kısmi"));
        db.CustomerTransactions.Sum(x => x.Debit - x.Credit).Should().Be(60);

        await CustomerService(db).CreateCollectionAsync(1, new CreateCustomerCollectionRequest(null, CustomerCollectionMethod.BankTransfer, 60, null, "Tam"));
        db.CustomerTransactions.Sum(x => x.Debit - x.Credit).Should().Be(0);
    }

    [Fact]
    public async Task Collection_cannot_exceed_balance()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, salePrice: 100);
        await SaleService(db).CreateAsync(CreditSaleRequest(customerId: 1, amount: 100));

        var act = () => CustomerService(db).CreateCollectionAsync(1, new CreateCustomerCollectionRequest(null, CustomerCollectionMethod.BankTransfer, 101, null, null));

        await act.Should().ThrowAsync<AppException>().WithMessage("Tahsilat tutarı müşteri borcundan büyük olamaz.");
    }

    [Fact]
    public async Task Cash_collection_creates_cash_in_but_bank_transfer_does_not()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, salePrice: 100);
        await SaleService(db).CreateAsync(CreditSaleRequest(customerId: 1, amount: 100));

        await CustomerService(db).CreateCollectionAsync(1, new CreateCustomerCollectionRequest(null, CustomerCollectionMethod.Cash, 40, null, null));
        await CustomerService(db).CreateCollectionAsync(1, new CreateCustomerCollectionRequest(null, CustomerCollectionMethod.BankTransfer, 20, null, null));

        db.CashTransactions.Should().ContainSingle(x => x.Type == CashTransactionType.CashIn && x.Amount == 40);
    }

    [Fact]
    public async Task On_account_refund_reduces_customer_balance_but_cash_refund_does_not()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, stock: 10, salePrice: 100);
        var sale = await SaleService(db).CreateAsync(CreditSaleRequest(customerId: 1, amount: 200, quantity: 2));

        await RefundService(db).CreateAsync(sale.Id, new CreateRefundRequest("Cari iade", PaymentMethod.OnAccount, [new CreateRefundItemRequest(sale.Items[0].Id, 1, true)]));
        db.CustomerTransactions.Sum(x => x.Debit - x.Credit).Should().Be(100);

        await RefundService(db).CreateAsync(sale.Id, new CreateRefundRequest("Nakit iade", PaymentMethod.Cash, [new CreateRefundItemRequest(sale.Items[0].Id, 1, true)]));
        db.CustomerTransactions.Sum(x => x.Debit - x.Credit).Should().Be(100);
    }

    [Fact]
    public async Task Overdue_report_returns_due_credit_sale()
    {
        var (db, connection) = TestDb.Create();
        await using var _ = connection;
        await SeedBaseAsync(db, salePrice: 100);
        await SaleService(db).CreateAsync(CreditSaleRequest(customerId: 1, amount: 100, dueDate: DateTime.Today.AddDays(-1)));

        var report = await new ReportService(db).CustomerSummaryAsync();

        report.OverdueReceivable.Should().BeGreaterThan(0);
        report.OverdueReceivables.Should().ContainSingle();
    }

    private static SaleService SaleService(AppDbContext db)
    {
        return new SaleService(db, db, new TestCurrentUser(), CustomerService(db));
    }

    private static RefundService RefundService(AppDbContext db)
    {
        return new RefundService(db, db, new TestCurrentUser(), CustomerService(db));
    }

    private static CustomerService CustomerService(AppDbContext db)
    {
        return new CustomerService(db, db, new TestCurrentUser());
    }

    private static CreateSaleRequest CreditSaleRequest(int customerId, decimal amount, decimal quantity = 1, DateTime? dueDate = null)
    {
        return new CreateSaleRequest(PaymentMethod.OnAccount, 0, [new CreateSaleItemRequest(1, quantity)], null, customerId, dueDate);
    }

    private static async Task SeedBaseAsync(AppDbContext db, bool customerActive = true, decimal creditLimit = 1000, decimal stock = 10, decimal salePrice = 10)
    {
        await SeedUserCashAndProductAsync(db, stock, salePrice);
        db.Customers.Add(new Customer { Code = "C-1", Name = "Müşteri", CustomerType = CustomerType.Individual, CreditLimit = creditLimit, IsActive = customerActive });
        await db.SaveChangesAsync();
    }

    private static async Task SeedUserCashAndProductAsync(AppDbContext db, decimal stock = 10, decimal salePrice = 10)
    {
        db.Users.Add(new User { FullName = "Admin", Email = "admin@test", PasswordHash = "x", Role = UserRole.Admin, IsActive = true });
        db.CashRegisters.Add(new CashRegister { Name = "Kasa", IsActive = true });
        db.Categories.Add(new Category { Name = "Kategori" });
        await db.SaveChangesAsync();
        db.CashSessions.Add(new CashSession { CashRegisterId = 1, UserId = 1, OpeningBalance = 100, Status = CashSessionStatus.Open });
        db.Products.Add(new Product { Name = "Ürün", Barcode = "B1", PurchasePrice = 4, SalePrice = salePrice, StockQuantity = stock, MinimumStockQuantity = 1, CategoryId = 1, IsActive = true });
        await db.SaveChangesAsync();
    }
}
