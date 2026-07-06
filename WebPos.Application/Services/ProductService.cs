using FluentValidation;
using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Application.Validation;
using WebPos.Domain.Entities;

namespace WebPos.Application.Services;

public sealed class ProductService(IAppDbContext db)
{
    private static ProductDto Map(Product product) => new(
        product.Id,
        product.Name,
        product.Barcode,
        product.PurchasePrice,
        product.SalePrice,
        product.StockQuantity,
        product.MinimumStockQuantity,
        product.CategoryId,
        product.Category?.Name ?? string.Empty,
        product.IsActive);

    public async Task<PagedResult<ProductDto>> GetAsync(ProductQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var products = db.Products.Include(x => x.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            products = products.Where(x => x.Name.Contains(search) || x.Barcode.Contains(search));
        }

        if (query.CategoryId is not null)
        {
            products = products.Where(x => x.CategoryId == query.CategoryId);
        }

        if (query.IsActive is not null)
        {
            products = products.Where(x => x.IsActive == query.IsActive);
        }

        var total = await products.CountAsync(cancellationToken);
        var items = await products
            .OrderBy(x => x.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => Map(x))
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductDto>(items, page, pageSize, total);
    }

    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await db.Products.Include(x => x.Category).FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Ürün bulunamadı.", 404);
        return Map(product);
    }

    public async Task<ProductDto> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        var product = await db.Products.Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Barcode == barcode && x.IsActive, cancellationToken)
            ?? throw new AppException("Barkoda ait ürün bulunamadı.", 404);
        return Map(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        await new CreateProductRequestValidator().ValidateAndThrowAsync(request, cancellationToken);
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        await EnsureBarcodeUniqueAsync(request.Barcode, null, cancellationToken);

        var product = new Product
        {
            Name = request.Name.Trim(),
            Barcode = request.Barcode.Trim(),
            PurchasePrice = request.PurchasePrice,
            SalePrice = request.SalePrice,
            StockQuantity = request.StockQuantity,
            MinimumStockQuantity = request.MinimumStockQuantity,
            CategoryId = request.CategoryId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDto> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        await new UpdateProductRequestValidator().ValidateAndThrowAsync(request, cancellationToken);
        var product = await db.Products.FindAsync([id], cancellationToken) ?? throw new AppException("Ürün bulunamadı.", 404);
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        await EnsureBarcodeUniqueAsync(request.Barcode, id, cancellationToken);

        product.Name = request.Name.Trim();
        product.Barcode = request.Barcode.Trim();
        product.PurchasePrice = request.PurchasePrice;
        product.SalePrice = request.SalePrice;
        product.StockQuantity = request.StockQuantity;
        product.MinimumStockQuantity = request.MinimumStockQuantity;
        product.CategoryId = request.CategoryId;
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

    private async Task EnsureBarcodeUniqueAsync(string barcode, int? excludedProductId, CancellationToken cancellationToken)
    {
        var normalized = barcode.Trim();
        var exists = await db.Products.AnyAsync(x => x.Barcode == normalized && x.Id != excludedProductId, cancellationToken);
        if (exists)
        {
            throw new AppException("Barkod zaten kayıtlı.");
        }
    }

    private async Task EnsureCategoryExistsAsync(int categoryId, CancellationToken cancellationToken)
    {
        var exists = await db.Categories.AnyAsync(x => x.Id == categoryId && x.IsActive, cancellationToken);
        if (!exists)
        {
            throw new AppException("Aktif kategori bulunamadı.");
        }
    }
}
