using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class HeldSaleService(IAppDbContext db, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<HeldSaleDto>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var heldSales = await db.HeldSales
            .Include(x => x.Items).ThenInclude(x => x.Product)
            .Where(x => x.UserId == currentUser.UserId && x.Status == HeldSaleStatus.Held)
            .OrderByDescending(x => x.HeldAt)
            .ToListAsync(cancellationToken);

        return heldSales.Select(Map).ToList();
    }

    public async Task<HeldSaleDto> HoldAsync(HoldSaleRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Items.Count == 0)
        {
            throw new AppException("Bekletilecek sepet boş olamaz.");
        }

        var grouped = request.Items
            .GroupBy(x => x.ProductId)
            .Select(x => new { ProductId = x.Key, Quantity = x.Sum(i => i.Quantity) })
            .ToList();

        if (grouped.Any(x => x.Quantity <= 0))
        {
            throw new AppException("Miktar pozitif olmalıdır.");
        }

        var productIds = grouped.Select(x => x.ProductId).ToList();
        var products = await db.Products.Where(x => productIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, cancellationToken);
        if (products.Count != grouped.Count)
        {
            throw new AppException("Ürün bulunamadı.");
        }

        foreach (var item in grouped)
        {
            var product = products[item.ProductId];
            if (!product.IsActive)
            {
                throw new AppException($"{product.Name} aktif değil.");
            }
        }

        var heldSale = new HeldSale
        {
            HoldNumber = $"H{DateTime.UtcNow:yyyyMMddHHmmssfff}",
            HeldAt = DateTime.UtcNow,
            UserId = currentUser.UserId,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            Status = HeldSaleStatus.Held
        };

        foreach (var item in grouped)
        {
            var product = products[item.ProductId];
            heldSale.Items.Add(new HeldSaleItem
            {
                ProductId = product.Id,
                ProductNameSnapshot = product.Name,
                Quantity = item.Quantity
            });
        }

        db.HeldSales.Add(heldSale);
        await db.SaveChangesAsync(cancellationToken);
        return Map(heldSale);
    }

    public async Task<HeldSaleDto> RecallAsync(int id, CancellationToken cancellationToken = default)
    {
        var heldSale = await db.HeldSales
            .Include(x => x.Items).ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == currentUser.UserId && x.Status == HeldSaleStatus.Held, cancellationToken)
            ?? throw new AppException("Bekleyen satış bulunamadı.", 404);

        foreach (var item in heldSale.Items)
        {
            if (item.Product is null || !item.Product.IsActive)
            {
                throw new AppException($"{item.ProductNameSnapshot} artık aktif değil.");
            }

            if (item.Product.StockQuantity < item.Quantity)
            {
                throw new AppException($"{item.ProductNameSnapshot} için yeterli stok yok.");
            }
        }

        heldSale.Status = HeldSaleStatus.Recalled;
        await db.SaveChangesAsync(cancellationToken);
        return Map(heldSale);
    }

    private static HeldSaleDto Map(HeldSale heldSale)
    {
        return new HeldSaleDto(
            heldSale.Id,
            heldSale.HoldNumber,
            heldSale.HeldAt,
            heldSale.Note,
            heldSale.Status,
            heldSale.Items.Select(x => new HeldSaleItemDto(
                x.ProductId,
                x.Product?.Name ?? x.ProductNameSnapshot,
                x.Quantity,
                x.Product?.StockQuantity ?? 0,
                x.Product?.IsActive ?? false)).ToList());
    }
}
