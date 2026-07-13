using FluentValidation;
using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;

namespace WebPos.Application.Services;

public sealed class CatalogProductService(IAppDbContext db)
{
    private static CatalogProductDto Map(CatalogProduct product) => new(
        product.Id,
        product.Barcode,
        product.Name,
        product.Brand,
        product.DefaultCategoryName,
        product.Unit,
        product.PackageInfo,
        product.ImageUrl,
        product.DataSource,
        product.VerificationStatus);

    public async Task<PagedResult<CatalogProductDto>> GetAsync(CatalogProductQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var catalog = db.CatalogProducts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            catalog = catalog.Where(x =>
                x.Barcode.Contains(search) ||
                x.Name.Contains(search) ||
                x.Brand.Contains(search) ||
                x.DefaultCategoryName.Contains(search));
        }

        var total = await catalog.CountAsync(cancellationToken);
        var items = await catalog
            .OrderBy(x => x.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => Map(x))
            .ToListAsync(cancellationToken);

        return new PagedResult<CatalogProductDto>(items, page, pageSize, total);
    }

    public async Task<CatalogProductDto> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        var normalized = barcode.Trim();
        var product = await db.CatalogProducts
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Barcode == normalized, cancellationToken)
            ?? throw new AppException("Katalogda barkoda ait ürün bulunamadı.", 404);
        return Map(product);
    }

    public async Task<CatalogProductDto> CreateAsync(CreateCatalogProductRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateCreateAsync(request, cancellationToken);
        var product = new CatalogProduct
        {
            Barcode = request.Barcode.Trim(),
            Name = request.Name.Trim(),
            Brand = request.Brand?.Trim() ?? string.Empty,
            DefaultCategoryName = request.DefaultCategoryName?.Trim() ?? string.Empty,
            Unit = string.IsNullOrWhiteSpace(request.Unit) ? "Adet" : request.Unit.Trim(),
            PackageInfo = EmptyToNull(request.PackageInfo),
            ImageUrl = EmptyToNull(request.ImageUrl),
            DataSource = string.IsNullOrWhiteSpace(request.DataSource) ? "Manual" : request.DataSource.Trim(),
            VerificationStatus = string.IsNullOrWhiteSpace(request.VerificationStatus) ? "Pending" : request.VerificationStatus.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        db.CatalogProducts.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        return Map(product);
    }

    private async Task ValidateCreateAsync(CreateCatalogProductRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Barcode))
        {
            throw new ValidationException("Barkod boş olamaz.");
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ValidationException("Ürün adı boş olamaz.");
        }

        var barcode = request.Barcode.Trim();
        var exists = await db.CatalogProducts.AnyAsync(x => x.Barcode == barcode, cancellationToken);
        if (exists)
        {
            throw new AppException("Bu barkod katalogda zaten kayıtlı.");
        }
    }

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
