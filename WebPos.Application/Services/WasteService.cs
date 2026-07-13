using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class WasteService(
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    AuditLogService auditLog)
{
    public async Task<WasteRecordDto> CreateAsync(CreateWasteRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Quantity <= 0)
        {
            throw new AppException("Fire miktarı sıfırdan büyük olmalıdır.");
        }

        WasteRecord? created = null;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var barcode = BarcodeNormalizer.Normalize(request.Barcode);
            var match = await db.ProductBarcodes.Include(x => x.Product)
                .FirstOrDefaultAsync(x => x.Barcode == barcode && x.IsActive && x.Product != null && x.Product.IsActive, cancellationToken)
                ?? throw new AppException("Barkoda ait aktif ürün bulunamadı.", 404);
            var product = match.Product!;
            var baseQuantity = request.Quantity * match.UnitMultiplier;
            if (baseQuantity > product.StockQuantity)
            {
                throw new AppException($"Yetersiz stok. Mevcut stok: {product.StockQuantity:N3} {product.Unit}.");
            }

            var previous = product.StockQuantity;
            product.StockQuantity -= baseQuantity;
            product.UpdatedAt = DateTime.UtcNow;
            created = new WasteRecord
            {
                ProductId = product.Id,
                Quantity = baseQuantity,
                EnteredQuantity = request.Quantity,
                ScannedBarcode = barcode,
                BarcodeType = match.BarcodeType,
                UnitMultiplier = match.UnitMultiplier,
                Reason = request.Reason,
                Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
                UserId = currentUser.UserId,
                CreatedAt = DateTime.UtcNow
            };
            db.WasteRecords.Add(created);
            await db.SaveChangesAsync(cancellationToken);
            db.StockMovements.Add(new StockMovement
            {
                ProductId = product.Id,
                MovementType = StockMovementType.Waste,
                Quantity = -baseQuantity,
                PreviousStock = previous,
                NewStock = product.StockQuantity,
                ReferenceType = nameof(WasteRecord),
                ReferenceId = created.Id,
                Description = request.Reason.ToString(),
                ScannedBarcode = barcode,
                UnitMultiplier = match.UnitMultiplier,
                CreatedAt = DateTime.UtcNow
            });
            auditLog.Add("WasteRecorded", nameof(WasteRecord), created.Id, new { product.Id, baseQuantity, request.Reason });
            await db.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        var productName = await db.Products.Where(x => x.Id == created!.ProductId).Select(x => x.Name).SingleAsync(cancellationToken);
        return new WasteRecordDto(created!.Id, created.ProductId, productName, created.Quantity, created.EnteredQuantity,
            created.ScannedBarcode, created.BarcodeType, created.UnitMultiplier, created.Reason, created.Note, created.CreatedAt);
    }
}
