using FluentValidation;
using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Application.Validation;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class ProductService(
    IAppDbContext db,
    ProductBarcodeService? barcodeService = null,
    BarcodeGenerationService? generationService = null,
    AuditLogService? auditLog = null)
{
    private static ProductDto Map(Product product) => new(
        product.Id, product.Name, product.Barcode, product.Brand, product.Unit,
        product.PurchasePrice, product.SalePrice, product.StockQuantity, product.MinimumStockQuantity,
        product.CategoryId, product.Category?.Name ?? string.Empty, product.CatalogProductId, product.IsActive);

    public async Task<PagedResult<ProductDto>> GetAsync(ProductQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var products = db.Products.Include(x => x.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            var normalized = new string(search.Where(x => !char.IsWhiteSpace(x)).ToArray()).ToUpperInvariant();
            products = products.Where(x => x.Name.Contains(search) || x.Barcode.Contains(search) || x.Brand.Contains(search) || x.Unit.Contains(search)
                || x.Barcodes.Any(b => b.IsActive && b.Barcode.Contains(normalized)));
        }
        if (query.CategoryId is not null) products = products.Where(x => x.CategoryId == query.CategoryId);
        if (query.IsActive is not null) products = products.Where(x => x.IsActive == query.IsActive);
        var total = await products.CountAsync(cancellationToken);
        var items = await products.OrderBy(x => x.Name).Skip((page - 1) * pageSize).Take(pageSize).Select(x => Map(x)).ToListAsync(cancellationToken);
        return new PagedResult<ProductDto>(items, page, pageSize, total);
    }

    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await db.Products.Include(x => x.Category).FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Ürün bulunamadı.", 404);
        return Map(product);
    }

    public async Task<BarcodeLookupDto> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        if (barcodeService is not null) return await barcodeService.LookupAsync(barcode, cancellationToken);
        var normalized = BarcodeNormalizer.Normalize(barcode);
        var match = await db.ProductBarcodes.AsNoTracking().Include(x => x.Product).ThenInclude(x => x!.Category)
            .FirstOrDefaultAsync(x => x.Barcode == normalized && x.IsActive && x.Product!.IsActive, cancellationToken);
        if (match is not null)
        {
            var value = match.Product!;
            return new BarcodeLookupDto(value.Id, value.Name, match.Barcode, match.BarcodeType, match.UnitMultiplier, match.IsPrimary,
                value.SalePrice, value.PurchasePrice, value.StockQuantity, value.Category?.Name ?? string.Empty, value.IsActive,
                value.Brand, value.Unit, value.CategoryId, value.MinimumStockQuantity, value.CatalogProductId);
        }
        throw new AppException("Barkoda ait aktif ürün bulunamadı.", 404);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        await new CreateProductRequestValidator().ValidateAndThrowAsync(request, cancellationToken);
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        var normalizedBarcode = string.IsNullOrWhiteSpace(request.Barcode) ? string.Empty : BarcodeNormalizer.Normalize(request.Barcode);
        if (normalizedBarcode.Length > 0) await EnsureBarcodeUniqueAsync(normalizedBarcode, null, cancellationToken);
        var catalogProduct = request.CatalogProductId is null ? null : await GetCatalogProductAsync(request.CatalogProductId.Value, cancellationToken);
        var product = new Product
        {
            Name = FirstNonEmpty(request.Name, catalogProduct?.Name), Barcode = normalizedBarcode,
            Brand = FirstNonEmpty(request.Brand, catalogProduct?.Brand), Unit = FirstNonEmpty(request.Unit, catalogProduct?.Unit, "Adet"),
            PurchasePrice = request.PurchasePrice, SalePrice = request.SalePrice, StockQuantity = request.StockQuantity,
            MinimumStockQuantity = request.MinimumStockQuantity, CategoryId = request.CategoryId, CatalogProductId = catalogProduct?.Id,
            IsActive = true, CreatedAt = DateTime.UtcNow
        };
        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        if (normalizedBarcode.Length > 0)
        {
            db.ProductBarcodes.Add(new ProductBarcode
            {
                ProductId = product.Id, Barcode = normalizedBarcode, BarcodeType = BarcodeType.Retail,
                UnitMultiplier = 1, IsPrimary = true, IsActive = true, CreatedAt = DateTime.UtcNow
            });
        }
        if (product.StockQuantity != 0)
        {
            db.StockMovements.Add(new StockMovement
            {
                ProductId = product.Id, MovementType = StockMovementType.Adjustment, Quantity = product.StockQuantity,
                PreviousStock = 0, NewStock = product.StockQuantity, ReferenceType = nameof(Product), ReferenceId = product.Id,
                CreatedAt = DateTime.UtcNow, Description = "Ürün başlangıç stoğu", ScannedBarcode = normalizedBarcode.Length == 0 ? null : normalizedBarcode,
                UnitMultiplier = normalizedBarcode.Length == 0 ? null : 1
            });
        }
        await db.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDto> QuickCreateFromBarcodeAsync(QuickCreateProductFromBarcodeRequest request, CancellationToken cancellationToken = default)
    {
        var product = await CreateAsync(new CreateProductRequest(request.Name, request.Barcode, request.PurchasePrice, request.SalePrice,
            request.StockQuantity, request.MinimumStockQuantity, request.CategoryId, request.Brand, request.Unit, request.CatalogProductId), cancellationToken);
        auditLog?.Add("ProductCreatedFromUnknownBarcode", nameof(Product), product.Id, new { barcode = BarcodeNormalizer.Normalize(request.Barcode) });
        await db.SaveChangesAsync(cancellationToken);
        return product;
    }

    public async Task<ProductDto> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        await new UpdateProductRequestValidator().ValidateAndThrowAsync(request, cancellationToken);
        var product = await db.Products.FindAsync([id], cancellationToken) ?? throw new AppException("Ürün bulunamadı.", 404);
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        var normalized = string.IsNullOrWhiteSpace(request.Barcode) ? string.Empty : BarcodeNormalizer.Normalize(request.Barcode);
        if (normalized.Length > 0 && normalized != product.Barcode) await EnsureBarcodeUniqueAsync(normalized, id, cancellationToken);
        var catalogProduct = request.CatalogProductId is null ? null : await GetCatalogProductAsync(request.CatalogProductId.Value, cancellationToken);
        product.Name = FirstNonEmpty(request.Name, catalogProduct?.Name);
        product.Barcode = normalized;
        product.Brand = FirstNonEmpty(request.Brand, catalogProduct?.Brand);
        product.Unit = FirstNonEmpty(request.Unit, catalogProduct?.Unit, "Adet");
        product.PurchasePrice = request.PurchasePrice;
        product.SalePrice = request.SalePrice;
        product.StockQuantity = request.StockQuantity;
        product.MinimumStockQuantity = request.MinimumStockQuantity;
        product.CategoryId = request.CategoryId;
        product.CatalogProductId = catalogProduct?.Id;
        product.IsActive = request.IsActive;
        product.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await db.Products.FindAsync([id], cancellationToken) ?? throw new AppException("Ürün bulunamadı.", 404);
        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string> GenerateInternalBarcodeAsync(CancellationToken cancellationToken = default)
    {
        var service = generationService ?? new BarcodeGenerationService(db, new BarcodeOptions());
        return await service.GenerateAsync(cancellationToken);
    }

    private async Task EnsureBarcodeUniqueAsync(string barcode, int? excludedProductId, CancellationToken cancellationToken)
    {
        var exists = await db.ProductBarcodes.AnyAsync(x => x.Barcode == barcode && x.IsActive && x.ProductId != excludedProductId, cancellationToken)
            || await db.Products.AnyAsync(x => x.Barcode == barcode && x.Id != excludedProductId, cancellationToken);
        if (exists) throw new AppException("Barkod zaten kayıtlı.", 409);
    }

    private async Task EnsureCategoryExistsAsync(int categoryId, CancellationToken cancellationToken)
    {
        if (!await db.Categories.AnyAsync(x => x.Id == categoryId && x.IsActive, cancellationToken)) throw new AppException("Aktif kategori bulunamadı.");
    }

    private async Task<CatalogProduct> GetCatalogProductAsync(int id, CancellationToken cancellationToken) =>
        await db.CatalogProducts.FirstOrDefaultAsync(x => x.Id == id, cancellationToken) ?? throw new AppException("Katalog ürünü bulunamadı.", 404);

    private static string FirstNonEmpty(params string?[] values) =>
        values.Select(x => x?.Trim()).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? string.Empty;
}
