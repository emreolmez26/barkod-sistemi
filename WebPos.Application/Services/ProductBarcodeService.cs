using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class ProductBarcodeService(
    IAppDbContext db,
    BarcodeGenerationService? generationService = null,
    AuditLogService? auditLog = null)
{
    private static ProductBarcodeDto Map(ProductBarcode value) => new(
        value.Id, value.ProductId, value.Barcode, value.BarcodeType, value.UnitMultiplier,
        value.IsPrimary, value.IsActive, value.Description, value.CreatedAt, value.UpdatedAt);

    public async Task<IReadOnlyList<ProductBarcodeDto>> GetAsync(int productId, CancellationToken cancellationToken = default)
    {
        await EnsureProductAsync(productId, cancellationToken);
        return await db.ProductBarcodes.Where(x => x.ProductId == productId)
            .OrderByDescending(x => x.IsPrimary).ThenByDescending(x => x.IsActive).ThenBy(x => x.Id)
            .Select(x => Map(x)).ToListAsync(cancellationToken);
    }

    public async Task<BarcodeLookupDto> LookupAsync(string barcode, CancellationToken cancellationToken = default)
    {
        var normalized = BarcodeNormalizer.Normalize(barcode);
        var match = await db.ProductBarcodes
            .AsNoTracking()
            .Include(x => x.Product).ThenInclude(x => x!.Category)
            .FirstOrDefaultAsync(x => x.Barcode == normalized && x.IsActive && x.Product!.IsActive, cancellationToken)
            ?? throw new AppException("Barkoda ait aktif ürün bulunamadı.", 404);

        var product = match.Product!;
        return new BarcodeLookupDto(
            product.Id, product.Name, match.Barcode, match.BarcodeType, match.UnitMultiplier,
            match.IsPrimary, product.SalePrice, product.PurchasePrice, product.StockQuantity,
            product.Category?.Name ?? string.Empty, product.IsActive, product.Brand, product.Unit,
            product.CategoryId, product.MinimumStockQuantity, product.CatalogProductId);
    }

    public async Task<ProductBarcodeDto> AddAsync(int productId, CreateProductBarcodeRequest request, CancellationToken cancellationToken = default)
    {
        var product = await EnsureProductAsync(productId, cancellationToken);
        var normalized = BarcodeNormalizer.Normalize(request.Barcode);
        ValidateMultiplier(request.BarcodeType, request.UnitMultiplier);
        await EnsureUniqueAsync(normalized, null, cancellationToken);

        var hasPrimary = await db.ProductBarcodes.AnyAsync(x => x.ProductId == productId && x.IsActive && x.IsPrimary, cancellationToken);
        var makePrimary = request.IsPrimary || !hasPrimary;
        if (makePrimary) await ClearPrimaryAsync(productId, cancellationToken);

        var entity = new ProductBarcode
        {
            ProductId = productId,
            Barcode = normalized,
            BarcodeType = request.BarcodeType,
            UnitMultiplier = request.BarcodeType == BarcodeType.Retail ? 1 : request.UnitMultiplier,
            IsPrimary = makePrimary,
            IsActive = true,
            Description = EmptyToNull(request.Description),
            CreatedAt = DateTime.UtcNow
        };
        db.ProductBarcodes.Add(entity);
        if (makePrimary) product.Barcode = normalized;
        auditLog?.Add("ProductBarcodeCreated", nameof(ProductBarcode), normalized, new { productId, entity.BarcodeType, entity.UnitMultiplier, entity.IsPrimary });
        await db.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    public async Task<ProductBarcodeDto> UpdateAsync(int productId, int barcodeId, UpdateProductBarcodeRequest request, CancellationToken cancellationToken = default)
    {
        var product = await EnsureProductAsync(productId, cancellationToken);
        var entity = await db.ProductBarcodes.FirstOrDefaultAsync(x => x.Id == barcodeId && x.ProductId == productId, cancellationToken)
            ?? throw new AppException("Ürün barkodu bulunamadı.", 404);
        var normalized = BarcodeNormalizer.Normalize(request.Barcode);
        ValidateMultiplier(request.BarcodeType, request.UnitMultiplier);
        await EnsureUniqueAsync(normalized, barcodeId, cancellationToken);
        if (!request.IsActive && entity.IsPrimary) throw new AppException("Primary barkod pasife alınamaz. Önce başka bir barkodu primary yapın.", 409);
        if (request.IsPrimary && request.IsActive) await ClearPrimaryAsync(productId, cancellationToken);

        entity.Barcode = normalized;
        entity.BarcodeType = request.BarcodeType;
        entity.UnitMultiplier = request.BarcodeType == BarcodeType.Retail ? 1 : request.UnitMultiplier;
        entity.IsPrimary = request.IsPrimary && request.IsActive;
        entity.IsActive = request.IsActive;
        entity.Description = EmptyToNull(request.Description);
        entity.UpdatedAt = DateTime.UtcNow;
        if (entity.IsPrimary) product.Barcode = normalized;
        auditLog?.Add("ProductBarcodeUpdated", nameof(ProductBarcode), entity.Id, new { productId, entity.Barcode, entity.BarcodeType, entity.UnitMultiplier, entity.IsPrimary, entity.IsActive });
        await db.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    public async Task DeactivateAsync(int productId, int barcodeId, CancellationToken cancellationToken = default)
    {
        var entity = await db.ProductBarcodes.FirstOrDefaultAsync(x => x.Id == barcodeId && x.ProductId == productId, cancellationToken)
            ?? throw new AppException("Ürün barkodu bulunamadı.", 404);
        if (entity.IsPrimary) throw new AppException("Primary barkod pasife alınamaz. Önce başka bir barkodu primary yapın.", 409);
        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        auditLog?.Add("ProductBarcodeDeactivated", nameof(ProductBarcode), entity.Id, new { productId, entity.Barcode });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<ProductBarcodeDto> SetPrimaryAsync(int productId, int barcodeId, CancellationToken cancellationToken = default)
    {
        var product = await EnsureProductAsync(productId, cancellationToken);
        var entity = await db.ProductBarcodes.FirstOrDefaultAsync(x => x.Id == barcodeId && x.ProductId == productId && x.IsActive, cancellationToken)
            ?? throw new AppException("Aktif ürün barkodu bulunamadı.", 404);
        await ClearPrimaryAsync(productId, cancellationToken);
        entity.IsPrimary = true;
        entity.UpdatedAt = DateTime.UtcNow;
        product.Barcode = entity.Barcode;
        auditLog?.Add("ProductPrimaryBarcodeChanged", nameof(Product), productId, new { barcodeId, entity.Barcode });
        await db.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    public async Task<ProductBarcodeDto> GenerateInternalAsync(int productId, CancellationToken cancellationToken = default)
    {
        if (generationService is null) throw new AppException("Barkod üretim servisi hazır değil.", 503);
        var barcode = await generationService.GenerateAsync(cancellationToken);
        var result = await AddAsync(productId, new CreateProductBarcodeRequest(barcode, BarcodeType.Internal, 1, false, "WebPos dahili barkod"), cancellationToken);
        auditLog?.Add("InternalBarcodeGenerated", nameof(Product), productId, new { barcode });
        await db.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task RecordLabelsGeneratedAsync(IEnumerable<int> productIds, CancellationToken cancellationToken = default)
    {
        var ids = productIds.Distinct().ToArray();
        auditLog?.Add("BarcodeLabelGenerated", nameof(Product), string.Join(',', ids), new { productIds = ids });
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Product> EnsureProductAsync(int productId, CancellationToken cancellationToken) =>
        await db.Products.FirstOrDefaultAsync(x => x.Id == productId, cancellationToken)
        ?? throw new AppException("Ürün bulunamadı.", 404);

    private async Task EnsureUniqueAsync(string barcode, int? excludedId, CancellationToken cancellationToken)
    {
        if (await db.ProductBarcodes.AnyAsync(x => x.Barcode == barcode && x.IsActive && x.Id != excludedId, cancellationToken))
            throw new AppException("Barkod başka bir üründe aktif olarak kayıtlı.", 409);
    }

    private async Task ClearPrimaryAsync(int productId, CancellationToken cancellationToken)
    {
        var primaries = await db.ProductBarcodes.Where(x => x.ProductId == productId && x.IsPrimary).ToListAsync(cancellationToken);
        foreach (var primary in primaries) primary.IsPrimary = false;
    }

    private static void ValidateMultiplier(BarcodeType type, decimal multiplier)
    {
        if (multiplier <= 0) throw new AppException("Barkod birim çarpanı sıfırdan büyük olmalıdır.");
        if (type == BarcodeType.Package && multiplier <= 1) throw new AppException("Paket/koli barkodu çarpanı 1'den büyük olmalıdır.");
    }

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
