using FluentValidation;
using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Application.Validation;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class SaleService(IAppDbContext db, IUnitOfWork unitOfWork, ICurrentUser currentUser, CustomerService? customerService = null)
{
    public async Task<IReadOnlyList<SaleDto>> GetAsync(SaleQuery query, CancellationToken cancellationToken = default)
    {
        var sales = db.Sales
            .Include(x => x.User)
            .Include(x => x.Customer)
            .Include(x => x.Items)
            .Include(x => x.Payments)
            .Include(x => x.Refunds).ThenInclude(x => x.Items).ThenInclude(x => x.SaleItem)
            .Include(x => x.Refunds).ThenInclude(x => x.Payments)
            .AsQueryable();

        if (query.StartDate is not null)
        {
            sales = sales.Where(x => x.SaleDate >= query.StartDate.Value);
        }

        if (query.EndDate is not null)
        {
            sales = sales.Where(x => x.SaleDate <= query.EndDate.Value);
        }

        if (query.PaymentMethod is not null)
        {
            sales = sales.Where(x => x.PaymentMethod == query.PaymentMethod);
        }

        if (query.Status is not null)
        {
            sales = sales.Where(x => x.Status == query.Status);
        }

        if (query.UserId is not null)
        {
            sales = sales.Where(x => x.UserId == query.UserId);
        }

        if (query.CustomerId is not null)
        {
            sales = sales.Where(x => x.CustomerId == query.CustomerId);
        }

        var result = await sales.OrderByDescending(x => x.SaleDate).Take(200).ToListAsync(cancellationToken);
        return result.Select(Map).ToList();
    }

    public async Task<SaleDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var sale = await db.Sales
            .Include(x => x.User)
            .Include(x => x.Customer)
            .Include(x => x.Items)
            .Include(x => x.Payments)
            .Include(x => x.Refunds).ThenInclude(x => x.User)
            .Include(x => x.Refunds).ThenInclude(x => x.Items).ThenInclude(x => x.SaleItem)
            .Include(x => x.Refunds).ThenInclude(x => x.Payments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Satış bulunamadı.", 404);
        return Map(sale);
    }

    public async Task<SaleDto> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken = default)
    {
        await new CreateSaleRequestValidator().ValidateAndThrowAsync(request, cancellationToken);
        Sale? createdSale = null;
        List<int> touchedProductIds = [];

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var groupedItems = request.Items
                .GroupBy(x => x.ProductId)
                .Select(x => new
                {
                    ProductId = x.Key,
                    Quantity = x.Sum(i => i.Quantity),
                    ScannedBarcode = x.Select(i => i.ScannedBarcode).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)),
                    UnitMultiplier = x.Select(i => i.UnitMultiplier).FirstOrDefault(value => value is > 0)
                })
                .ToList();

            var productIds = groupedItems.Select(x => x.ProductId).ToList();
            var products = await db.Products.Where(x => productIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, cancellationToken);

            if (products.Count != groupedItems.Count)
            {
                throw new AppException("Olmayan ürün satılamaz.");
            }

            foreach (var item in groupedItems)
            {
                var product = products[item.ProductId];
                if (!product.IsActive)
                {
                    throw new AppException($"{product.Name} aktif değil.");
                }

                if (product.StockQuantity < item.Quantity)
                {
                    throw new AppException("Yeterli stok bulunmamaktadır.");
                }
            }

            var subtotal = groupedItems.Sum(x => products[x.ProductId].SalePrice * x.Quantity);
            if (request.DiscountAmount > subtotal)
            {
                throw new AppException("İndirim ara toplamdan büyük olamaz.");
            }

            var totalAmount = subtotal - request.DiscountAmount;
            var paymentLines = request.Payments?.Count > 0
                ? request.Payments.GroupBy(x => x.PaymentMethod).Select(x => new CreateSalePaymentRequest(x.Key, x.Sum(p => p.Amount))).ToList()
                : [new CreateSalePaymentRequest(request.PaymentMethod, totalAmount)];

            if (paymentLines.Any(x => x.PaymentMethod == PaymentMethod.Split))
            {
                throw new AppException("Ödeme kalemleri nakit, kart veya cari olmalıdır.");
            }

            if (paymentLines.Sum(x => x.Amount) != totalAmount)
            {
                throw new AppException("Ödeme toplamı satış toplamına eşit olmalıdır.");
            }

            var onAccountAmount = paymentLines.Where(x => x.PaymentMethod == PaymentMethod.OnAccount).Sum(x => x.Amount);
            Customer? customer = null;
            if (onAccountAmount > 0)
            {
                if (request.CustomerId is null)
                {
                    throw new AppException("Cari satış için müşteri seçilmelidir.");
                }

                if (customerService is null)
                {
                    throw new AppException("Cari satış servisi hazır değil.");
                }

                customer = await customerService.GetActiveCustomerAsync(request.CustomerId.Value, cancellationToken);
                await customerService.EnsureCreditLimitAsync(customer, onAccountAmount, cancellationToken);
            }

            var sale = new Sale
            {
                SaleNumber = $"S{DateTime.UtcNow:yyyyMMddHHmmssfff}",
                SaleDate = DateTime.UtcNow,
                Subtotal = subtotal,
                DiscountAmount = request.DiscountAmount,
                TotalAmount = totalAmount,
                PaymentMethod = paymentLines.Count > 1 ? PaymentMethod.Split : paymentLines[0].PaymentMethod,
                CustomerId = request.CustomerId,
                DueDate = onAccountAmount > 0 ? request.DueDate?.Date : null,
                Status = SaleStatus.Completed,
                UserId = currentUser.UserId
            };

            foreach (var item in groupedItems)
            {
                var product = products[item.ProductId];
                var updatedRows = await db.Products
                    .Where(x => x.Id == product.Id && x.StockQuantity >= item.Quantity)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.StockQuantity, x => x.StockQuantity - item.Quantity)
                        .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken);

                if (updatedRows == 0)
                {
                    throw new AppException("Yetersiz stok veya eşzamanlı stok değişimi oluştu.", 409);
                }

                var newStock = await db.Products
                    .AsNoTracking()
                    .Where(x => x.Id == product.Id)
                    .Select(x => x.StockQuantity)
                    .FirstAsync(cancellationToken);
                var previousStock = newStock + item.Quantity;
                SyncTrackedStock(product, newStock);
                touchedProductIds.Add(product.Id);

                sale.Items.Add(new SaleItem
                {
                    ProductId = product.Id,
                    ProductNameSnapshot = product.Name,
                    Quantity = item.Quantity,
                    UnitPrice = product.SalePrice,
                    CostPriceSnapshot = product.PurchasePrice,
                    LineTotal = product.SalePrice * item.Quantity,
                    ScannedBarcode = item.ScannedBarcode,
                    UnitMultiplier = item.UnitMultiplier
                });

                db.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    MovementType = StockMovementType.Sale,
                    Quantity = item.Quantity,
                    PreviousStock = previousStock,
                    NewStock = newStock,
                    ReferenceType = nameof(Sale),
                    CreatedAt = DateTime.UtcNow,
                    Description = "POS satışı"
                    ,ScannedBarcode = item.ScannedBarcode
                    ,UnitMultiplier = item.UnitMultiplier
                });
            }

            foreach (var payment in paymentLines)
            {
                sale.Payments.Add(new Payment
                {
                    PaymentMethod = payment.PaymentMethod,
                    Amount = payment.Amount,
                    CreatedAt = DateTime.UtcNow
                });
            }

            db.Sales.Add(sale);
            await db.SaveChangesAsync(cancellationToken);

            var cashAmount = paymentLines.Where(x => x.PaymentMethod == PaymentMethod.Cash).Sum(x => x.Amount);
            if (cashAmount > 0)
            {
                var session = await db.CashSessions
                    .Include(x => x.Transactions)
                    .FirstOrDefaultAsync(x => x.UserId == currentUser.UserId && x.Status == CashSessionStatus.Open, cancellationToken)
                    ?? throw new AppException("Nakit satış için açık kasa vardiyası bulunmalıdır.");

                session.Transactions.Add(new CashTransaction
                {
                    Type = CashTransactionType.CashSale,
                    Amount = cashAmount,
                    Description = $"Nakit satış {sale.SaleNumber}",
                    UserId = currentUser.UserId,
                    ReferenceType = nameof(Sale),
                    ReferenceId = sale.Id,
                    CreatedAt = DateTime.UtcNow
                });
            }

            if (onAccountAmount > 0)
            {
                await customerService!.AddCustomerTransactionAsync(customer!.Id, CustomerTransactionType.CreditSale, onAccountAmount, 0, nameof(Sale), sale.Id, $"Cari satış {sale.SaleNumber}", sale.DueDate, cancellationToken);
            }

            foreach (var movement in db.StockMovements.Local.Where(x => x.ReferenceType == nameof(Sale) && x.ReferenceId is null))
            {
                movement.ReferenceId = sale.Id;
            }

            await db.SaveChangesAsync(cancellationToken);
            createdSale = sale;
        }, cancellationToken);

        await ReloadTrackedProductsAsync(touchedProductIds, cancellationToken);
        return await GetByIdAsync(createdSale!.Id, cancellationToken);
    }

    public static SaleDto Map(Sale sale)
    {
        var refundedQuantities = sale.Refunds
            .SelectMany(x => x.Items)
            .GroupBy(x => x.SaleItemId)
            .ToDictionary(x => x.Key, x => x.Sum(i => i.Quantity));

        return new SaleDto(
            sale.Id,
            sale.SaleNumber,
            sale.SaleDate,
            sale.Subtotal,
            sale.DiscountAmount,
            sale.TotalAmount,
            sale.PaymentMethod,
            sale.Status,
            sale.User?.FullName ?? string.Empty,
            sale.CustomerId,
            sale.Customer?.Name,
            sale.DueDate,
            sale.Items.Select(x =>
            {
                var refunded = refundedQuantities.GetValueOrDefault(x.Id);
                return new SaleItemDto(x.Id, x.ProductId, x.ProductNameSnapshot, x.Quantity, x.UnitPrice, x.LineTotal, refunded, Math.Max(0, x.Quantity - refunded), x.ScannedBarcode, x.UnitMultiplier);
            }).ToList(),
            sale.Payments.Select(x => new PaymentDto(x.PaymentMethod, x.Amount, x.CreatedAt)).ToList(),
            sale.Refunds.OrderByDescending(x => x.RefundDate).Select(x => RefundService.Map(x)).ToList());
    }

    private void SyncTrackedStock(Product product, decimal stockQuantity)
    {
        product.StockQuantity = stockQuantity;
        if (db is DbContext context)
        {
            var property = context.Entry(product).Property(x => x.StockQuantity);
            property.OriginalValue = stockQuantity;
            property.IsModified = false;
        }
    }

    private async Task ReloadTrackedProductsAsync(IEnumerable<int> productIds, CancellationToken cancellationToken)
    {
        if (db is not DbContext context)
        {
            return;
        }

        var ids = productIds.ToHashSet();
        foreach (var entry in context.ChangeTracker.Entries<Product>().Where(x => ids.Contains(x.Entity.Id)).ToList())
        {
            await entry.ReloadAsync(cancellationToken);
        }
    }
}
