using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class PurchaseService(IAppDbContext db, IUnitOfWork unitOfWork, ICurrentUser currentUser, SupplierService supplierService, ProductCostService productCostService)
{
    public async Task<PagedResult<PurchaseListDto>> GetAsync(PurchaseQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var purchases = db.Purchases.Include(x => x.Supplier).AsQueryable();

        if (query.StartDate is not null)
        {
            purchases = purchases.Where(x => x.PurchaseDate >= query.StartDate.Value.Date);
        }

        if (query.EndDate is not null)
        {
            var end = query.EndDate.Value.Date.AddDays(1);
            purchases = purchases.Where(x => x.PurchaseDate < end);
        }

        if (query.SupplierId is not null)
        {
            purchases = purchases.Where(x => x.SupplierId == query.SupplierId);
        }

        if (!string.IsNullOrWhiteSpace(query.DocumentNumber))
        {
            var document = query.DocumentNumber.Trim();
            purchases = purchases.Where(x => x.DocumentNumber != null && x.DocumentNumber.Contains(document));
        }

        if (query.PaymentStatus is not null)
        {
            purchases = purchases.Where(x => x.PaymentStatus == query.PaymentStatus);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            purchases = purchases.Where(x => x.PurchaseNumber.Contains(search) || (x.Supplier != null && x.Supplier.Name.Contains(search)));
        }

        var total = await purchases.CountAsync(cancellationToken);
        var items = await purchases
            .OrderByDescending(x => x.PurchaseDate)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PurchaseListDto>(items.Select(MapList).ToList(), page, pageSize, total);
    }

    public async Task<PurchaseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var purchase = await QueryDetails()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Alış bulunamadı.", 404);
        return Map(purchase);
    }

    public async Task<PurchaseDto> CreateAsync(CreatePurchaseRequest request, CancellationToken cancellationToken = default)
    {
        Purchase? created = null;
        List<int> touchedProductIds = [];
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (request.Items.Count == 0)
            {
                throw new AppException("Alışta en az bir ürün olmalıdır.");
            }

            var supplier = await db.Suppliers.FirstOrDefaultAsync(x => x.Id == request.SupplierId && x.IsActive, cancellationToken)
                ?? throw new AppException("Pasif veya bulunamayan tedarikçi ile alış yapılamaz.");

            var productIds = request.Items.Select(x => x.ProductId).Distinct().ToList();
            var products = await db.Products.Where(x => productIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, cancellationToken);
            if (products.Count != productIds.Count)
            {
                throw new AppException("Alış satırında bulunamayan ürün var.");
            }

            foreach (var item in request.Items)
            {
                if (item.Quantity <= 0 || item.UnitCost < 0 || item.DiscountAmount < 0 || item.TaxRate < 0)
                {
                    throw new AppException("Alış satır miktar, maliyet, iskonto ve vergi değerlerini kontrol edin.");
                }

                if (!products[item.ProductId].IsActive)
                {
                    throw new AppException($"{products[item.ProductId].Name} aktif değil.");
                }
            }

            var calculatedItems = request.Items.Select(item =>
            {
                var multiplier = item.UnitMultiplier is > 0 ? item.UnitMultiplier.Value : 1;
                var baseQuantity = item.Quantity * multiplier;
                var gross = baseQuantity * item.UnitCost;
                if (item.DiscountAmount > gross)
                {
                    throw new AppException("Satır iskonto tutarı satır brüt tutarından büyük olamaz.");
                }

                var taxable = gross - item.DiscountAmount;
                var tax = Math.Round(taxable * item.TaxRate / 100, 2, MidpointRounding.AwayFromZero);
                return new
                {
                    Request = item,
                    UnitMultiplier = multiplier,
                    BaseQuantity = baseQuantity,
                    Gross = gross,
                    Tax = tax,
                    LineTotal = taxable + tax
                };
            }).ToList();

            var subtotal = calculatedItems.Sum(x => x.Gross);
            var discount = calculatedItems.Sum(x => x.Request.DiscountAmount);
            var taxAmount = calculatedItems.Sum(x => x.Tax);
            var total = calculatedItems.Sum(x => x.LineTotal);

            if (request.InitialPaymentAmount < 0 || request.InitialPaymentAmount > total)
            {
                throw new AppException("İlk ödeme tutarı alış toplamını aşamaz.");
            }

            if (request.InitialPaymentAmount > 0 && request.InitialPaymentMethod is null)
            {
                throw new AppException("İlk ödeme yöntemi seçilmelidir.");
            }

            var purchase = new Purchase
            {
                PurchaseNumber = $"A{DateTime.UtcNow:yyyyMMddHHmmssfff}",
                SupplierId = supplier.Id,
                PurchaseDate = request.PurchaseDate?.Date ?? DateTime.UtcNow,
                DocumentNumber = EmptyToNull(request.DocumentNumber),
                Notes = EmptyToNull(request.Notes),
                Subtotal = subtotal,
                DiscountAmount = discount,
                TaxAmount = taxAmount,
                TotalAmount = total,
                PaidAmount = request.InitialPaymentAmount,
                RemainingAmount = total - request.InitialPaymentAmount,
                PaymentStatus = PaymentStatus(total, request.InitialPaymentAmount),
                PurchaseStatus = PurchaseStatus.Completed,
                UserId = currentUser.UserId,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var calculated in calculatedItems)
            {
                var product = products[calculated.Request.ProductId];
                var previousStock = product.StockQuantity;
                var newStock = previousStock + calculated.BaseQuantity;
                var oldCost = product.PurchasePrice;

                productCostService.ApplyWeightedAveragePurchase(product, previousStock, calculated.BaseQuantity, calculated.Request.UnitCost);
                product.UpdatedAt = DateTime.UtcNow;
                await db.Products
                    .Where(x => x.Id == product.Id)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.StockQuantity, x => x.StockQuantity + calculated.BaseQuantity)
                        .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken);
                SyncTrackedStock(product, newStock);
                touchedProductIds.Add(product.Id);

                purchase.Items.Add(new PurchaseItem
                {
                    ProductId = product.Id,
                    ProductNameSnapshot = product.Name,
                    Quantity = calculated.BaseQuantity,
                    EnteredQuantity = calculated.Request.Quantity,
                    ScannedBarcode = calculated.Request.ScannedBarcode,
                    UnitMultiplier = calculated.UnitMultiplier,
                    UnitCost = calculated.Request.UnitCost,
                    DiscountAmount = calculated.Request.DiscountAmount,
                    TaxRate = calculated.Request.TaxRate,
                    TaxAmount = calculated.Tax,
                    LineTotal = calculated.LineTotal
                });

                db.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    MovementType = StockMovementType.Purchase,
                    Quantity = calculated.BaseQuantity,
                    PreviousStock = previousStock,
                    NewStock = newStock,
                    ReferenceType = nameof(Purchase),
                    CreatedAt = DateTime.UtcNow,
                    Description = purchase.PurchaseNumber,
                    ScannedBarcode = calculated.Request.ScannedBarcode,
                    UnitMultiplier = calculated.UnitMultiplier
                });

                if (oldCost != product.PurchasePrice)
                {
                    // Cost changes are persisted on Product; the stock movement keeps the purchase reference.
                }
            }

            db.Purchases.Add(purchase);
            await db.SaveChangesAsync(cancellationToken);

            foreach (var movement in db.StockMovements.Local.Where(x => x.ReferenceType == nameof(Purchase) && x.ReferenceId is null))
            {
                movement.ReferenceId = purchase.Id;
                movement.Description = purchase.PurchaseNumber;
            }

            await supplierService.AddSupplierTransactionAsync(supplier.Id, SupplierTransactionType.Purchase, total, 0, nameof(Purchase), purchase.Id, $"Alış {purchase.PurchaseNumber}", cancellationToken);

            if (request.InitialPaymentAmount > 0)
            {
                var payment = new SupplierPayment
                {
                    SupplierId = supplier.Id,
                    PurchaseId = purchase.Id,
                    PaymentDate = purchase.PurchaseDate,
                    PaymentMethod = request.InitialPaymentMethod!.Value,
                    Amount = request.InitialPaymentAmount,
                    Description = $"İlk ödeme {purchase.PurchaseNumber}",
                    UserId = currentUser.UserId,
                    CreatedAt = DateTime.UtcNow
                };
                db.SupplierPayments.Add(payment);
                await db.SaveChangesAsync(cancellationToken);

                await supplierService.AddSupplierTransactionAsync(supplier.Id, SupplierTransactionType.Payment, 0, request.InitialPaymentAmount, nameof(SupplierPayment), payment.Id, payment.Description, cancellationToken);
                if (payment.PaymentMethod == SupplierPaymentMethod.Cash)
                {
                    await supplierService.AddCashOutAsync(payment.Amount, $"Tedarikçi ödemesi {supplier.Name}", nameof(SupplierPayment), payment.Id, cancellationToken);
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            created = purchase;
        }, cancellationToken);

        await ReloadTrackedProductsAsync(touchedProductIds, cancellationToken);
        return await GetByIdAsync(created!.Id, cancellationToken);
    }

    public async Task<PurchaseReturnDto> CreateReturnAsync(int purchaseId, CreatePurchaseReturnRequest request, CancellationToken cancellationToken = default)
    {
        PurchaseReturn? created = null;
        List<int> touchedProductIds = [];
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                throw new AppException("İade sebebi zorunludur.");
            }

            if (request.Items.Count == 0)
            {
                throw new AppException("İade için en az bir satır seçilmelidir.");
            }

            var purchase = await QueryDetails().FirstOrDefaultAsync(x => x.Id == purchaseId, cancellationToken)
                ?? throw new AppException("Alış bulunamadı.", 404);

            var quantities = request.Items
                .GroupBy(x => x.PurchaseItemId)
                .ToDictionary(x => x.Key, x => x.Sum(i => i.Quantity));

            var returnEntity = new PurchaseReturn
            {
                ReturnNumber = $"AI{DateTime.UtcNow:yyyyMMddHHmmssfff}",
                PurchaseId = purchase.Id,
                SupplierId = purchase.SupplierId,
                ReturnDate = request.ReturnDate?.Date ?? DateTime.UtcNow,
                Reason = request.Reason.Trim(),
                UserId = currentUser.UserId,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var pair in quantities)
            {
                if (pair.Value <= 0)
                {
                    throw new AppException("İade miktarı pozitif olmalıdır.");
                }

                var purchaseItem = purchase.Items.FirstOrDefault(x => x.Id == pair.Key)
                    ?? throw new AppException("Alış satırı bulunamadı.");

                var returned = purchase.Returns.SelectMany(x => x.Items).Where(x => x.PurchaseItemId == purchaseItem.Id).Sum(x => x.Quantity);
                var returnable = purchaseItem.Quantity - returned;
                if (pair.Value > returnable)
                {
                    throw new AppException("Alınandan fazla iade yapılamaz.");
                }

                var product = await db.Products.FirstAsync(x => x.Id == purchaseItem.ProductId, cancellationToken);
                var updatedRows = await db.Products
                    .Where(x => x.Id == product.Id && x.StockQuantity >= pair.Value)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.StockQuantity, x => x.StockQuantity - pair.Value)
                        .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken);

                if (updatedRows == 0)
                {
                    throw new AppException("İade için yeterli stok yok veya eşzamanlı stok değişimi oluştu.", 409);
                }

                var newStock = await db.Products
                    .AsNoTracking()
                    .Where(x => x.Id == product.Id)
                    .Select(x => x.StockQuantity)
                    .FirstAsync(cancellationToken);
                var previousStock = newStock + pair.Value;
                SyncTrackedStock(product, newStock);
                touchedProductIds.Add(product.Id);

                var unitReturnAmount = purchaseItem.Quantity == 0 ? purchaseItem.UnitCost : purchaseItem.LineTotal / purchaseItem.Quantity;
                var lineTotal = Math.Round(unitReturnAmount * pair.Value, 2, MidpointRounding.AwayFromZero);
                returnEntity.TotalAmount += lineTotal;
                returnEntity.Items.Add(new PurchaseReturnItem
                {
                    PurchaseItemId = purchaseItem.Id,
                    ProductId = product.Id,
                    Quantity = pair.Value,
                    UnitCost = purchaseItem.UnitCost,
                    LineTotal = lineTotal
                });

                db.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    MovementType = StockMovementType.PurchaseReturn,
                    Quantity = -pair.Value,
                    PreviousStock = previousStock,
                    NewStock = newStock,
                    ReferenceType = nameof(PurchaseReturn),
                    CreatedAt = DateTime.UtcNow,
                    Description = returnEntity.ReturnNumber
                });
            }

            purchase.RemainingAmount = Math.Max(0, purchase.RemainingAmount - returnEntity.TotalAmount);
            purchase.PaymentStatus = purchase.RemainingAmount == 0
                ? PurchasePaymentStatus.Paid
                : purchase.PaidAmount == 0 ? PurchasePaymentStatus.Unpaid : PurchasePaymentStatus.PartiallyPaid;

            db.PurchaseReturns.Add(returnEntity);
            await db.SaveChangesAsync(cancellationToken);

            foreach (var movement in db.StockMovements.Local.Where(x => x.ReferenceType == nameof(PurchaseReturn) && x.ReferenceId is null))
            {
                movement.ReferenceId = returnEntity.Id;
                movement.Description = returnEntity.ReturnNumber;
            }

            await supplierService.AddSupplierTransactionAsync(purchase.SupplierId, SupplierTransactionType.PurchaseReturn, 0, returnEntity.TotalAmount, nameof(PurchaseReturn), returnEntity.Id, $"Alış iadesi {returnEntity.ReturnNumber}", cancellationToken);

            var allReturned = purchase.Items.All(item =>
            {
                var previous = purchase.Returns.SelectMany(x => x.Items).Where(x => x.PurchaseItemId == item.Id).Sum(x => x.Quantity);
                var current = returnEntity.Items.Where(x => x.PurchaseItemId == item.Id).Sum(x => x.Quantity);
                return previous + current >= item.Quantity;
            });
            purchase.PurchaseStatus = allReturned ? PurchaseStatus.FullyReturned : PurchaseStatus.PartiallyReturned;

            await db.SaveChangesAsync(cancellationToken);
            created = returnEntity;
        }, cancellationToken);

        await ReloadTrackedProductsAsync(touchedProductIds, cancellationToken);
        return MapReturn(created!);
    }

    public static PurchaseListDto MapList(Purchase purchase)
    {
        return new PurchaseListDto(
            purchase.Id,
            purchase.PurchaseNumber,
            purchase.PurchaseDate,
            purchase.SupplierId,
            purchase.Supplier?.Name ?? string.Empty,
            purchase.DocumentNumber,
            purchase.TotalAmount,
            purchase.PaidAmount,
            purchase.RemainingAmount,
            purchase.PaymentStatus,
            purchase.PurchaseStatus);
    }

    private IQueryable<Purchase> QueryDetails()
    {
        return db.Purchases
            .Include(x => x.Supplier)
            .Include(x => x.User)
            .Include(x => x.Items)
            .Include(x => x.Payments)
            .Include(x => x.Returns).ThenInclude(x => x.Items);
    }

    private static PurchaseDto Map(Purchase purchase)
    {
        var returnedQuantities = purchase.Returns
            .SelectMany(x => x.Items)
            .GroupBy(x => x.PurchaseItemId)
            .ToDictionary(x => x.Key, x => x.Sum(i => i.Quantity));

        return new PurchaseDto(
            purchase.Id,
            purchase.PurchaseNumber,
            purchase.PurchaseDate,
            purchase.SupplierId,
            purchase.Supplier?.Name ?? string.Empty,
            purchase.DocumentNumber,
            purchase.Subtotal,
            purchase.DiscountAmount,
            purchase.TaxAmount,
            purchase.TotalAmount,
            purchase.PaidAmount,
            purchase.RemainingAmount,
            purchase.PaymentStatus,
            purchase.PurchaseStatus,
            purchase.Notes,
            purchase.User?.FullName ?? string.Empty,
            purchase.Items.Select(x =>
            {
                var returned = returnedQuantities.GetValueOrDefault(x.Id);
                return new PurchaseItemDto(x.Id, x.ProductId, x.ProductNameSnapshot, x.Quantity, x.UnitCost, x.DiscountAmount, x.TaxRate, x.TaxAmount, x.LineTotal, returned, Math.Max(0, x.Quantity - returned), x.EnteredQuantity, x.ScannedBarcode, x.UnitMultiplier);
            }).ToList(),
            purchase.Payments.OrderByDescending(x => x.PaymentDate).Select(x => new SupplierPaymentDto(x.Id, x.SupplierId, x.PurchaseId, x.PaymentDate, x.PaymentMethod, x.Amount, x.ReferenceNumber, x.Description)).ToList(),
            purchase.Returns.OrderByDescending(x => x.ReturnDate).Select(MapReturn).ToList());
    }

    private static PurchaseReturnDto MapReturn(PurchaseReturn purchaseReturn)
    {
        return new PurchaseReturnDto(
            purchaseReturn.Id,
            purchaseReturn.ReturnNumber,
            purchaseReturn.PurchaseId,
            purchaseReturn.ReturnDate,
            purchaseReturn.TotalAmount,
            purchaseReturn.Reason,
            purchaseReturn.Items.Select(x => new PurchaseReturnItemDto(x.Id, x.PurchaseItemId, x.ProductId, x.PurchaseItem?.ProductNameSnapshot ?? string.Empty, x.Quantity, x.UnitCost, x.LineTotal)).ToList());
    }

    private static PurchasePaymentStatus PaymentStatus(decimal total, decimal paid)
    {
        if (paid <= 0)
        {
            return PurchasePaymentStatus.Unpaid;
        }

        return paid >= total ? PurchasePaymentStatus.Paid : PurchasePaymentStatus.PartiallyPaid;
    }

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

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
