using Microsoft.EntityFrameworkCore;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class ReportService(IAppDbContext db)
{
    public Task<DailyReportDto> TodayAsync(CancellationToken cancellationToken = default) => DailyAsync(DateTime.Today, cancellationToken);

    public async Task<MobileDashboardDto> MobileDashboardAsync(CancellationToken cancellationToken = default)
    {
        var start = DateTime.Today;
        var end = start.AddDays(1);
        var sales = db.Sales.Where(x => x.Status == SaleStatus.Completed && x.SaleDate >= start && x.SaleDate < end);
        var saleCount = await sales.CountAsync(cancellationToken);
        var revenue = await sales.SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0;
        var payments = db.Payments.Where(x => x.Sale != null && x.Sale.Status == SaleStatus.Completed && x.Sale.SaleDate >= start && x.Sale.SaleDate < end);
        var cash = await payments.Where(x => x.PaymentMethod == PaymentMethod.Cash).SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var card = await payments.Where(x => x.PaymentMethod == PaymentMethod.Card).SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var credit = await payments.Where(x => x.PaymentMethod == PaymentMethod.OnAccount).SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var collections = await db.CustomerCollections.Where(x => x.CollectionDate >= start && x.CollectionDate < end)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var criticalStock = await db.Products.CountAsync(x => x.IsActive && x.StockQuantity <= x.MinimumStockQuantity, cancellationToken);
        var overdue = await CustomerSummaryAsync(cancellationToken);
        var supplierDebt = await db.SupplierTransactions.SumAsync(x => (decimal?)(x.Debit - x.Credit), cancellationToken) ?? 0;
        return new MobileDashboardDto(revenue, saleCount, cash, card, credit, collections, criticalStock, overdue.OverdueReceivable, supplierDebt);
    }

    public async Task<DailyReportDto> DailyAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var start = date.Date;
        var end = start.AddDays(1);
        return await BuildSummaryAsync(start, end, cancellationToken);
    }

    public async Task<DateRangeReportDto> DateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
    {
        var start = startDate.Date;
        var end = endDate.Date.AddDays(1);
        var summary = await BuildSummaryAsync(start, end, cancellationToken);
        var top = await TopProductsAsync(start, end, 10, cancellationToken);
        return new DateRangeReportDto(start, end.AddDays(-1), summary, top);
    }

    public Task<IReadOnlyList<TopProductDto>> TopProductsAsync(CancellationToken cancellationToken = default)
    {
        return TopProductsAsync(null, null, 10, cancellationToken);
    }

    public async Task<IReadOnlyList<LowStockProductDto>> LowStockAsync(CancellationToken cancellationToken = default)
    {
        var products = await db.Products
            .Where(x => x.IsActive && x.StockQuantity <= x.MinimumStockQuantity)
            .Select(x => new LowStockProductDto(x.Id, x.Name, x.Barcode, x.StockQuantity, x.MinimumStockQuantity))
            .ToListAsync(cancellationToken);

        return products
            .OrderBy(x => x.StockQuantity)
            .ThenBy(x => x.Name)
            .ToList();
    }

    public async Task<PurchaseReportDto> PurchaseSummaryAsync(DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default)
    {
        var start = startDate?.Date ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var end = (endDate?.Date ?? DateTime.Today).AddDays(1);

        var purchases = await db.Purchases
            .Include(x => x.Supplier)
            .Where(x => x.PurchaseStatus != PurchaseStatus.Cancelled && x.PurchaseDate >= start && x.PurchaseDate < end)
            .ToListAsync(cancellationToken);

        var payments = await db.SupplierPayments
            .Where(x => x.PaymentDate >= start && x.PaymentDate < end)
            .ToListAsync(cancellationToken);

        var returns = await db.PurchaseReturns
            .Where(x => x.ReturnDate >= start && x.ReturnDate < end)
            .ToListAsync(cancellationToken);

        var allTransactions = await db.SupplierTransactions.ToListAsync(cancellationToken);

        var purchaseItems = await db.PurchaseItems
            .Include(x => x.Purchase)
            .Where(x => x.Purchase != null && x.Purchase.PurchaseStatus != PurchaseStatus.Cancelled && x.Purchase.PurchaseDate >= start && x.Purchase.PurchaseDate < end)
            .ToListAsync(cancellationToken);

        var supplierPurchases = purchases
            .GroupBy(x => new { x.SupplierId, SupplierName = x.Supplier?.Name ?? string.Empty })
            .Select(x => new SupplierPurchaseTotalDto(x.Key.SupplierId, x.Key.SupplierName, x.Sum(i => i.TotalAmount)))
            .OrderByDescending(x => x.TotalAmount)
            .Take(10)
            .ToList();

        var topProducts = purchaseItems
            .GroupBy(x => new { x.ProductId, x.ProductNameSnapshot })
            .Select(x => new TopPurchasedProductDto(x.Key.ProductId, x.Key.ProductNameSnapshot, x.Sum(i => i.Quantity), x.Sum(i => i.LineTotal)))
            .OrderByDescending(x => x.QuantityPurchased)
            .ThenByDescending(x => x.TotalAmount)
            .Take(10)
            .ToList();

        return new PurchaseReportDto(
            start,
            end.AddDays(-1),
            purchases.Sum(x => x.TotalAmount),
            payments.Sum(x => x.Amount),
            returns.Sum(x => x.TotalAmount),
            allTransactions.Sum(x => x.Debit - x.Credit),
            supplierPurchases,
            topProducts);
    }

    public async Task<CustomerReportDto> CustomerSummaryAsync(CancellationToken cancellationToken = default)
    {
        var customers = await db.Customers
            .Include(x => x.Transactions)
            .Where(x => x.IsActive)
            .ToListAsync(cancellationToken);

        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var todayCollections = await db.CustomerCollections
            .Where(x => x.CollectionDate >= today && x.CollectionDate < tomorrow)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;

        var balances = customers
            .Select(x => new CustomerBalanceReportDto(x.Id, x.Name, x.Phone ?? string.Empty, x.Transactions.Sum(t => t.Debit - t.Credit)))
            .Where(x => x.Balance > 0)
            .OrderByDescending(x => x.Balance)
            .ToList();

        var overdue = customers
            .SelectMany(x => x.Transactions
                .Where(t => t.TransactionType == CustomerTransactionType.CreditSale && t.DueDate != null && t.DueDate.Value.Date < today)
                .Select(t => new OverdueReceivableDto(x.Id, x.Name, Math.Max(0, t.BalanceAfter), t.DueDate!.Value)))
            .Where(x => x.Amount > 0)
            .OrderBy(x => x.DueDate)
            .ToList();

        return new CustomerReportDto(
            balances.Sum(x => x.Balance),
            overdue.Sum(x => x.Amount),
            todayCollections,
            balances.Take(20).ToList(),
            overdue.Take(20).ToList());
    }

    private async Task<DailyReportDto> BuildSummaryAsync(DateTime start, DateTime end, CancellationToken cancellationToken)
    {
        var sales = db.Sales.Where(x => x.Status == SaleStatus.Completed && x.SaleDate >= start && x.SaleDate < end);
        var saleCount = await sales.CountAsync(cancellationToken);
        var totalRevenue = await sales.SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0;
        var cashTotal = await sales.Where(x => x.PaymentMethod == PaymentMethod.Cash).SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0;
        var cardTotal = await sales.Where(x => x.PaymentMethod == PaymentMethod.Card).SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0;
        var totalProducts = await db.SaleItems.Where(x => x.Sale != null && x.Sale.Status == SaleStatus.Completed && x.Sale.SaleDate >= start && x.Sale.SaleDate < end).SumAsync(x => (decimal?)x.Quantity, cancellationToken) ?? 0;
        return new DailyReportDto(saleCount, totalRevenue, cashTotal, cardTotal, saleCount == 0 ? 0 : totalRevenue / saleCount, totalProducts);
    }

    private async Task<IReadOnlyList<TopProductDto>> TopProductsAsync(DateTime? start, DateTime? end, int limit, CancellationToken cancellationToken)
    {
        var saleItems = db.SaleItems
            .Where(x => x.Sale != null && x.Sale.Status == SaleStatus.Completed);

        if (start is not null)
        {
            saleItems = saleItems.Where(x => x.Sale!.SaleDate >= start.Value);
        }

        if (end is not null)
        {
            saleItems = saleItems.Where(x => x.Sale!.SaleDate < end.Value);
        }

        var rows = await saleItems
            .Select(x => new
            {
                x.ProductId,
                x.ProductNameSnapshot,
                x.Quantity,
                x.LineTotal
            })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => new { x.ProductId, x.ProductNameSnapshot })
            .Select(x => new TopProductDto(x.Key.ProductId, x.Key.ProductNameSnapshot, x.Sum(i => i.Quantity), x.Sum(i => i.LineTotal)))
            .OrderByDescending(x => x.QuantitySold)
            .ThenByDescending(x => x.Revenue)
            .Take(limit)
            .ToList();
    }
}
