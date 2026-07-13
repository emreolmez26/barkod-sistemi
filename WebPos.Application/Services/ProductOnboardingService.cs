using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;

namespace WebPos.Application.Services;

public sealed class ProductOnboardingService(IAppDbContext db, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<ProductOnboardingSessionDto>> GetSessionsAsync(CancellationToken cancellationToken = default)
    {
        var sessions = await db.ProductOnboardingSessions
            .Include(x => x.Entries)
            .AsNoTracking()
            .OrderByDescending(x => x.StartedAt)
            .Take(50)
            .ToListAsync(cancellationToken);

        return sessions.Select(MapSession).ToList();
    }

    public async Task<ProductOnboardingSessionDto> CreateSessionAsync(CreateProductOnboardingSessionRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new AppException("Kurulum oturumu adı zorunludur.");
        }

        var session = new ProductOnboardingSession
        {
            Name = request.Name.Trim(),
            Status = "Active",
            StartedByUserId = currentUser.UserId,
            StartedAt = DateTime.UtcNow
        };
        db.ProductOnboardingSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return MapSession(session);
    }

    public async Task<ProductOnboardingEntryDto> AddEntryAsync(int sessionId, AddProductOnboardingEntryRequest request, CancellationToken cancellationToken = default)
    {
        var session = await db.ProductOnboardingSessions
            .Include(x => x.Entries)
            .FirstOrDefaultAsync(x => x.Id == sessionId, cancellationToken)
            ?? throw new AppException("Kurulum oturumu bulunamadı.", 404);

        if (session.Status != "Active")
        {
            throw new AppException("Tamamlanan kurulum oturumuna ürün eklenemez.", 409);
        }

        if (string.IsNullOrWhiteSpace(request.Barcode))
        {
            throw new AppException("Barkod zorunludur.");
        }

        if (request.Quantity < 0 || request.SalePrice < 0)
        {
            throw new AppException("Miktar ve satış fiyatı negatif olamaz.");
        }

        var barcode = BarcodeNormalizer.Normalize(request.Barcode);
        var existing = session.Entries.FirstOrDefault(x => x.Barcode == barcode);
        if (existing is not null)
        {
            existing.Quantity += request.Quantity;
            existing.SalePrice = request.SalePrice > 0 ? request.SalePrice : existing.SalePrice;
            existing.ProductId = request.ProductId ?? existing.ProductId;
            existing.UnitMultiplier = request.UnitMultiplier > 0 ? request.UnitMultiplier : existing.UnitMultiplier;
            existing.BarcodeType = request.BarcodeType;
            await db.SaveChangesAsync(cancellationToken);
            return MapEntry(existing);
        }

        var entry = new ProductOnboardingEntry
        {
            SessionId = session.Id,
            ProductId = request.ProductId,
            Barcode = barcode,
            Quantity = request.Quantity,
            SalePrice = request.SalePrice,
            UnitMultiplier = request.UnitMultiplier > 0 ? request.UnitMultiplier : 1,
            BarcodeType = request.BarcodeType,
            CreatedAt = DateTime.UtcNow
        };
        db.ProductOnboardingEntries.Add(entry);
        await db.SaveChangesAsync(cancellationToken);
        return MapEntry(entry);
    }

    public async Task<ProductOnboardingSessionDto> CompleteAsync(int sessionId, CancellationToken cancellationToken = default)
    {
        var session = await db.ProductOnboardingSessions
            .Include(x => x.Entries)
            .FirstOrDefaultAsync(x => x.Id == sessionId, cancellationToken)
            ?? throw new AppException("Kurulum oturumu bulunamadı.", 404);
        session.Status = "Completed";
        session.CompletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return MapSession(session);
    }

    private static ProductOnboardingSessionDto MapSession(ProductOnboardingSession session) => new(
        session.Id,
        session.Name,
        session.Status,
        session.StartedAt,
        session.CompletedAt,
        session.Entries.Count);

    private static ProductOnboardingEntryDto MapEntry(ProductOnboardingEntry entry) => new(
        entry.Id,
        entry.ProductId,
        entry.Barcode,
        entry.Quantity,
        entry.SalePrice,
        entry.CreatedAt,
        entry.UnitMultiplier,
        entry.BarcodeType);
}
