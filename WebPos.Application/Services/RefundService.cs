using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class RefundService(IAppDbContext db, IUnitOfWork unitOfWork, ICurrentUser currentUser, CustomerService? customerService = null)
{
    public async Task<RefundDto> CreateAsync(int saleId, CreateRefundRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new AppException("İade sebebi zorunludur.");
        }

        if (request.Items.Count == 0)
        {
            throw new AppException("İade edilecek ürün seçilmelidir.");
        }

        Refund? createdRefund = null;
        List<int> touchedProductIds = [];

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var sale = await db.Sales
                .Include(x => x.Items)
                .Include(x => x.Customer)
                .FirstOrDefaultAsync(x => x.Id == saleId, cancellationToken)
                ?? throw new AppException("Satış bulunamadı.", 404);

            if (sale.Status == SaleStatus.Cancelled)
            {
                throw new AppException("İptal edilmiş satış iade edilemez.");
            }

            var grouped = request.Items
                .GroupBy(x => x.SaleItemId)
                .Select(x => new { SaleItemId = x.Key, Quantity = x.Sum(i => i.Quantity), ReturnToStock = x.Any(i => i.ReturnToStock) })
                .ToList();

            if (grouped.Any(x => x.Quantity <= 0))
            {
                throw new AppException("İade miktarı pozitif olmalıdır.");
            }

            var saleItemIds = grouped.Select(x => x.SaleItemId).ToList();
            var saleItems = sale.Items.Where(x => saleItemIds.Contains(x.Id)).ToDictionary(x => x.Id);
            if (saleItems.Count != grouped.Count)
            {
                throw new AppException("Satış kalemi bulunamadı.");
            }

            var refundedQuantities = await db.RefundItems
                .Where(x => saleItemIds.Contains(x.SaleItemId))
                .GroupBy(x => x.SaleItemId)
                .Select(x => new { SaleItemId = x.Key, Quantity = x.Sum(i => i.Quantity) })
                .ToDictionaryAsync(x => x.SaleItemId, x => x.Quantity, cancellationToken);

            var productIds = saleItems.Values.Select(x => x.ProductId).Distinct().ToList();
            var products = await db.Products.Where(x => productIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, cancellationToken);

            var refund = new Refund
            {
                RefundNumber = $"R{DateTime.UtcNow:yyyyMMddHHmmssfff}",
                SaleId = sale.Id,
                RefundDate = DateTime.UtcNow,
                UserId = currentUser.UserId,
                Reason = request.Reason.Trim(),
                PaymentMethod = request.PaymentMethod
            };

            foreach (var item in grouped)
            {
                var saleItem = saleItems[item.SaleItemId];
                var alreadyRefunded = refundedQuantities.GetValueOrDefault(saleItem.Id);
                var refundable = saleItem.Quantity - alreadyRefunded;
                if (item.Quantity > refundable)
                {
                    throw new AppException($"{saleItem.ProductNameSnapshot} için satılandan fazla iade yapılamaz.");
                }

                var lineTotal = saleItem.UnitPrice * item.Quantity;
                refund.Items.Add(new RefundItem
                {
                    SaleItemId = saleItem.Id,
                    ProductId = saleItem.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = saleItem.UnitPrice,
                    LineTotal = lineTotal,
                    ReturnToStock = item.ReturnToStock
                });

                if (item.ReturnToStock)
                {
                    var product = products[saleItem.ProductId];
                    var previousStock = product.StockQuantity;
                    await db.Products
                        .Where(x => x.Id == product.Id)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.StockQuantity, x => x.StockQuantity + item.Quantity)
                            .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken);
                    var newStock = await db.Products
                        .AsNoTracking()
                        .Where(x => x.Id == product.Id)
                        .Select(x => x.StockQuantity)
                        .FirstAsync(cancellationToken);
                    SyncTrackedStock(product, newStock);
                    touchedProductIds.Add(product.Id);

                    db.StockMovements.Add(new StockMovement
                    {
                        ProductId = product.Id,
                        MovementType = StockMovementType.Refund,
                        Quantity = item.Quantity,
                        PreviousStock = previousStock,
                        NewStock = newStock,
                        ReferenceType = nameof(Refund),
                        CreatedAt = DateTime.UtcNow,
                        Description = request.Reason.Trim()
                    });
                }
            }

            refund.TotalAmount = refund.Items.Sum(x => x.LineTotal);
            refund.Payments.Add(new RefundPayment
            {
                PaymentMethod = request.PaymentMethod,
                Amount = refund.TotalAmount
            });

            db.Refunds.Add(refund);
            await db.SaveChangesAsync(cancellationToken);

            if (refund.PaymentMethod == PaymentMethod.Cash)
            {
                var session = await db.CashSessions
                    .Include(x => x.Transactions)
                    .FirstOrDefaultAsync(x => x.UserId == currentUser.UserId && x.Status == CashSessionStatus.Open, cancellationToken)
                    ?? throw new AppException("Nakit iade için açık kasa vardiyası bulunmalıdır.");

                session.Transactions.Add(new CashTransaction
                {
                    Type = CashTransactionType.CashRefund,
                    Amount = refund.TotalAmount,
                    Description = $"Nakit iade {refund.RefundNumber}",
                    UserId = currentUser.UserId,
                    ReferenceType = nameof(Refund),
                    ReferenceId = refund.Id,
                    CreatedAt = DateTime.UtcNow
                });
            }

            if (refund.PaymentMethod == PaymentMethod.OnAccount)
            {
                if (sale.CustomerId is null)
                {
                    throw new AppException("Cari iade için satışta müşteri bulunmalıdır.");
                }

                if (customerService is null)
                {
                    throw new AppException("Cari iade servisi hazır değil.");
                }

                await customerService.AddCustomerTransactionAsync(sale.CustomerId.Value, CustomerTransactionType.SaleRefund, 0, refund.TotalAmount, nameof(Refund), refund.Id, $"Cari iade {refund.RefundNumber}", null, cancellationToken);
            }

            foreach (var movement in db.StockMovements.Local.Where(x => x.ReferenceType == nameof(Refund) && x.ReferenceId is null))
            {
                movement.ReferenceId = refund.Id;
            }

            await db.SaveChangesAsync(cancellationToken);
            await UpdateSaleStatusAsync(sale.Id, cancellationToken);
            createdRefund = refund;
        }, cancellationToken);

        await ReloadTrackedProductsAsync(touchedProductIds, cancellationToken);
        return await GetByIdAsync(createdRefund!.Id, cancellationToken);
    }

    private async Task UpdateSaleStatusAsync(int saleId, CancellationToken cancellationToken)
    {
        var sale = await db.Sales.Include(x => x.Items).FirstAsync(x => x.Id == saleId, cancellationToken);
        var itemIds = sale.Items.Select(x => x.Id).ToList();
        var refunded = await db.RefundItems
            .Where(x => itemIds.Contains(x.SaleItemId))
            .GroupBy(x => x.SaleItemId)
            .Select(x => new { SaleItemId = x.Key, Quantity = x.Sum(i => i.Quantity) })
            .ToDictionaryAsync(x => x.SaleItemId, x => x.Quantity, cancellationToken);

        if (sale.Items.All(x => refunded.GetValueOrDefault(x.Id) >= x.Quantity))
        {
            sale.Status = SaleStatus.Refunded;
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<RefundDto> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var refund = await db.Refunds
            .Include(x => x.User)
            .Include(x => x.Items)
            .Include(x => x.Payments)
            .FirstAsync(x => x.Id == id, cancellationToken);

        var productIds = refund.Items.Select(x => x.ProductId).Distinct().ToList();
        var names = await db.Products.Where(x => productIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
        return Map(refund, names);
    }

    public static RefundDto Map(Refund refund, IReadOnlyDictionary<int, string>? productNames = null)
    {
        return new RefundDto(
            refund.Id,
            refund.RefundNumber,
            refund.SaleId,
            refund.RefundDate,
            refund.User?.FullName ?? string.Empty,
            refund.TotalAmount,
            refund.Reason,
            refund.PaymentMethod,
            refund.Items.Select(x => new RefundItemDto(
                x.Id,
                x.SaleItemId,
                x.ProductId,
                productNames?.GetValueOrDefault(x.ProductId) ?? x.SaleItem?.ProductNameSnapshot ?? string.Empty,
                x.Quantity,
                x.UnitPrice,
                x.LineTotal,
                x.ReturnToStock)).ToList(),
            refund.Payments.Select(x => new RefundPaymentDto(x.PaymentMethod, x.Amount)).ToList());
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
