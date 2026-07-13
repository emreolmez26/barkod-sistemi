using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class StockCountService(
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    AuditLogService auditLog)
{
    public async Task<IReadOnlyList<StockCountDto>> GetOpenAsync(CancellationToken cancellationToken = default)
    {
        var counts = await QueryDetails()
            .Where(x => x.Status == StockCountStatus.Open)
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync(cancellationToken);
        return counts.Select(Map).ToList();
    }

    public async Task<StockCountDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var count = await QueryDetails().FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Stok sayımı bulunamadı.", 404);
        return Map(count);
    }

    public async Task<StockCountDto> CreateAsync(CreateStockCountRequest request, CancellationToken cancellationToken = default)
    {
        var name = string.IsNullOrWhiteSpace(request.Name)
            ? $"Mobil Sayım {DateTime.Now:dd.MM.yyyy HH:mm}"
            : request.Name.Trim();
        var count = new StockCount
        {
            Name = name,
            StartedByUserId = currentUser.UserId,
            StartedAt = DateTime.UtcNow
        };
        db.StockCounts.Add(count);
        await db.SaveChangesAsync(cancellationToken);
        auditLog.Add("StockCountStarted", nameof(StockCount), count.Id, new { count.Name });
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(count.Id, cancellationToken);
    }

    public async Task<StockCountItemDto> CountByBarcodeAsync(int id, CountStockByBarcodeRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Quantity < 0)
        {
            throw new AppException("Sayılan miktar negatif olamaz.");
        }

        var count = await db.StockCounts.Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == StockCountStatus.Open, cancellationToken)
            ?? throw new AppException("Açık stok sayımı bulunamadı.", 404);
        var barcode = BarcodeNormalizer.Normalize(request.Barcode);
        var match = await db.ProductBarcodes.Include(x => x.Product)
            .FirstOrDefaultAsync(x => x.Barcode == barcode && x.IsActive && x.Product != null && x.Product.IsActive, cancellationToken)
            ?? throw new AppException("Barkoda ait aktif ürün bulunamadı.", 404);
        var baseQuantity = request.Quantity * match.UnitMultiplier;
        var item = count.Items.FirstOrDefault(x => x.ProductId == match.ProductId);

        if (item is null)
        {
            item = new StockCountItem
            {
                ProductId = match.ProductId,
                ExpectedQuantity = match.Product!.StockQuantity
            };
            count.Items.Add(item);
        }

        item.CountedQuantity = baseQuantity;
        item.EnteredQuantity = request.Quantity;
        item.ScannedBarcode = barcode;
        item.BarcodeType = match.BarcodeType;
        item.UnitMultiplier = match.UnitMultiplier;
        item.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return MapItem(item, match.Product!);
    }

    public async Task<StockCountDto> CompleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var count = await db.StockCounts.Include(x => x.Items)
                .FirstOrDefaultAsync(x => x.Id == id && x.Status == StockCountStatus.Open, cancellationToken)
                ?? throw new AppException("Açık stok sayımı bulunamadı.", 404);
            if (count.Items.Count == 0)
            {
                throw new AppException("Sayımı tamamlamak için en az bir ürün sayılmalıdır.");
            }

            var products = await db.Products
                .Where(x => count.Items.Select(i => i.ProductId).Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, cancellationToken);

            foreach (var item in count.Items)
            {
                var product = products[item.ProductId];
                var previous = product.StockQuantity;
                var difference = item.CountedQuantity - previous;
                product.StockQuantity = item.CountedQuantity;
                product.UpdatedAt = DateTime.UtcNow;
                db.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    MovementType = StockMovementType.Adjustment,
                    Quantity = difference,
                    PreviousStock = previous,
                    NewStock = item.CountedQuantity,
                    ReferenceType = nameof(StockCount),
                    ReferenceId = count.Id,
                    Description = count.Name,
                    ScannedBarcode = item.ScannedBarcode,
                    UnitMultiplier = item.UnitMultiplier,
                    CreatedAt = DateTime.UtcNow
                });
            }

            count.Status = StockCountStatus.Completed;
            count.CompletedAt = DateTime.UtcNow;
            auditLog.Add("StockCountCompleted", nameof(StockCount), count.Id, new { itemCount = count.Items.Count });
            await db.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return await GetAsync(id, cancellationToken);
    }

    private IQueryable<StockCount> QueryDetails() => db.StockCounts
        .AsNoTracking()
        .Include(x => x.Items)
        .ThenInclude(x => x.Product);

    private static StockCountDto Map(StockCount count) => new(
        count.Id, count.Name, count.Status, count.StartedAt, count.CompletedAt, count.Items.Count,
        count.Items.OrderByDescending(x => x.UpdatedAt).Select(x => MapItem(x, x.Product!)).ToList());

    private static StockCountItemDto MapItem(StockCountItem item, Product product) => new(
        item.Id, item.ProductId, product.Name, item.ExpectedQuantity, item.CountedQuantity,
        item.EnteredQuantity, item.ScannedBarcode, item.BarcodeType, item.UnitMultiplier, product.Unit, item.UpdatedAt);
}
