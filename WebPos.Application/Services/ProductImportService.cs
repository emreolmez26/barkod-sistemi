using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class ProductImportService(IAppDbContext db, IUnitOfWork unitOfWork, ICurrentUser currentUser, AuditLogService? auditLog = null)
{
    public IReadOnlyList<ProductImportTemplateColumnDto> TemplateColumns() =>
    [
        new("ProductCode", "Ürün Kodu", false),
        new("Barcode", "Barkod", true),
        new("Barcode2", "Ek Barkod 1", false),
        new("Barcode3", "Ek Barkod 2", false),
        new("PackageBarcode", "Koli/Paket Barkodu", false),
        new("PackageMultiplier", "Koli/Paket Çarpanı", false),
        new("SupplierBarcode", "Tedarikçi Barkodu", false),
        new("Name", "Ürün Adı", true),
        new("Brand", "Marka", false),
        new("Category", "Kategori", true),
        new("PurchasePrice", "Alış Fiyatı", false),
        new("SalePrice", "Satış Fiyatı", true),
        new("StockQuantity", "Stok", false),
        new("MinimumStockQuantity", "Minimum Stok", false),
        new("Unit", "Birim", false),
        new("IsActive", "Aktif", false)
    ];

    public async Task<ProductImportJobDto> FinalizeAsync(FinalizeProductImportRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.ImportKey))
        {
            throw new AppException("Import anahtarı zorunludur.");
        }

        if (request.Rows.Count == 0)
        {
            throw new AppException("Import için en az bir satır olmalıdır.");
        }

        ProductImportJob? job = null;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var existingJob = await db.ProductImportJobs.FirstOrDefaultAsync(x => x.ImportKey == request.ImportKey.Trim(), cancellationToken);
            if (existingJob is not null)
            {
                throw new AppException("Bu import işlemi daha önce finalize edilmiş.", 409);
            }

            job = new ProductImportJob
            {
                ImportKey = request.ImportKey.Trim(),
                FileName = string.IsNullOrWhiteSpace(request.FileName) ? "products-import" : request.FileName.Trim(),
                Status = "Importing",
                TotalRows = request.Rows.Count,
                CreatedByUserId = currentUser.UserId,
                CreatedAt = DateTime.UtcNow
            };
            db.ProductImportJobs.Add(job);
            await db.SaveChangesAsync(cancellationToken);

            var seenBarcodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var categories = await db.Categories.Where(x => x.IsActive).ToDictionaryAsync(x => x.Name, StringComparer.OrdinalIgnoreCase, cancellationToken);

            foreach (var row in request.Rows)
            {
                var barcode = BarcodeNormalizer.Normalize(row.Barcode);
                var rowBarcodes = GetBarcodes(row);
                var name = row.Name.Trim();
                var rowErrors = ValidateRow(row, categories, seenBarcodes);
                var barcodeValues = rowBarcodes.Select(x => x.Barcode).ToList();
                var databaseMatches = await db.ProductBarcodes
                    .Where(x => barcodeValues.Contains(x.Barcode) && x.IsActive)
                    .Select(x => new { x.ProductId, x.Barcode })
                    .ToListAsync(cancellationToken);
                if (databaseMatches.Select(x => x.ProductId).Distinct().Count() > 1)
                {
                    rowErrors = rowErrors.Append(("BARCODE_CONFLICT", "Satırdaki barkodlar birden fazla mevcut ürüne ait.")).ToList();
                }
                if (rowErrors.Count > 0)
                {
                    foreach (var error in rowErrors)
                    {
                        AddError(job, row, error.Code, error.Message);
                    }
                    continue;
                }

                foreach (var candidate in rowBarcodes) seenBarcodes.Add(candidate.Barcode);
                var existingProductId = databaseMatches.Select(x => (int?)x.ProductId).FirstOrDefault();
                var existingProduct = existingProductId is null
                    ? await db.Products.FirstOrDefaultAsync(x => x.Barcode == barcode, cancellationToken)
                    : await db.Products.FirstOrDefaultAsync(x => x.Id == existingProductId.Value, cancellationToken);
                if (existingProduct is not null)
                {
                    await ApplyDuplicateStrategyAsync(job, existingProduct, row, categories[row.Category!.Trim()], request.DuplicateStrategy, cancellationToken);
                    if (request.DuplicateStrategy != ProductImportDuplicateStrategy.Skip)
                    {
                        await AddMissingBarcodesAsync(existingProduct, rowBarcodes, cancellationToken);
                    }
                    continue;
                }

                var product = new Product
                {
                    Name = name,
                    Barcode = barcode,
                    Brand = row.Brand?.Trim() ?? string.Empty,
                    Unit = string.IsNullOrWhiteSpace(row.Unit) ? "Adet" : row.Unit.Trim(),
                    PurchasePrice = row.PurchasePrice,
                    SalePrice = row.SalePrice,
                    StockQuantity = row.StockQuantity,
                    MinimumStockQuantity = row.MinimumStockQuantity,
                    CategoryId = categories[row.Category!.Trim()].Id,
                    IsActive = row.IsActive,
                    CreatedAt = DateTime.UtcNow
                };
                db.Products.Add(product);
                await db.SaveChangesAsync(cancellationToken);
                foreach (var candidate in rowBarcodes)
                {
                    db.ProductBarcodes.Add(new ProductBarcode
                    {
                        ProductId = product.Id,
                        Barcode = candidate.Barcode,
                        BarcodeType = candidate.Type,
                        UnitMultiplier = candidate.Multiplier,
                        IsPrimary = candidate.IsPrimary,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                if (product.StockQuantity != 0)
                {
                    db.StockMovements.Add(new StockMovement
                    {
                        ProductId = product.Id,
                        MovementType = StockMovementType.Adjustment,
                        Quantity = product.StockQuantity,
                        PreviousStock = 0,
                        NewStock = product.StockQuantity,
                        ReferenceType = nameof(ProductImportJob),
                        ReferenceId = job.Id,
                        CreatedAt = DateTime.UtcNow,
                        Description = $"Ürün import başlangıç stoğu: {job.FileName}"
                    });
                }

                job.SuccessfulRows++;
            }

            job.FailedRows = job.Errors.Count;
            job.Status = job.FailedRows > 0 ? "CompletedWithErrors" : "Completed";
            job.CompletedAt = DateTime.UtcNow;
            auditLog?.Add("ProductBarcodeImportCompleted", nameof(ProductImportJob), job.Id, new { job.SuccessfulRows, job.FailedRows, job.SkippedRows, job.UpdatedRows });
            await db.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return Map(job!);
    }

    public async Task<string> ExportCsvAsync(ProductQuery query, CancellationToken cancellationToken = default)
    {
        var products = db.Products.Include(x => x.Category).AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            products = products.Where(x => x.Name.Contains(search) || x.Barcode.Contains(search) || x.Brand.Contains(search));
        }

        if (query.CategoryId is not null)
        {
            products = products.Where(x => x.CategoryId == query.CategoryId);
        }

        if (query.IsActive is not null)
        {
            products = products.Where(x => x.IsActive == query.IsActive);
        }

        var lines = new List<string>
        {
            "ProductCode,Barcode,Barcode2,Barcode3,PackageBarcode,PackageMultiplier,SupplierBarcode,Name,Brand,Category,PurchasePrice,SalePrice,StockQuantity,MinimumStockQuantity,Unit,IsActive"
        };

        var items = await products.OrderBy(x => x.Name).Take(5000).ToListAsync(cancellationToken);
        lines.AddRange(items.Select(x => string.Join(",", [
            Escape(x.Id.ToString()),
            Escape(x.Barcode),
            "", "", "", "", "",
            Escape(x.Name),
            Escape(x.Brand),
            Escape(x.Category?.Name ?? string.Empty),
            x.PurchasePrice.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            x.SalePrice.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            x.StockQuantity.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
            x.MinimumStockQuantity.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
            Escape(x.Unit),
            x.IsActive ? "true" : "false"
        ])));
        return string.Join(Environment.NewLine, lines);
    }

    private async Task ApplyDuplicateStrategyAsync(ProductImportJob job, Product product, ProductImportRowDto row, Category category, ProductImportDuplicateStrategy strategy, CancellationToken cancellationToken)
    {
        if (strategy == ProductImportDuplicateStrategy.Skip)
        {
            job.SkippedRows++;
            return;
        }

        var previousStock = product.StockQuantity;
        product.PurchasePrice = row.PurchasePrice;
        product.SalePrice = row.SalePrice;

        if (strategy == ProductImportDuplicateStrategy.PriceAndStockUpdate || strategy == ProductImportDuplicateStrategy.UpdateAllowedFields)
        {
            product.StockQuantity = row.StockQuantity;
            product.MinimumStockQuantity = row.MinimumStockQuantity;
            var delta = row.StockQuantity - previousStock;
            if (delta != 0)
            {
                db.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    MovementType = StockMovementType.Adjustment,
                    Quantity = delta,
                    PreviousStock = previousStock,
                    NewStock = row.StockQuantity,
                    ReferenceType = nameof(ProductImportJob),
                    ReferenceId = job.Id,
                    CreatedAt = DateTime.UtcNow,
                    Description = $"Import stok güncellemesi: {job.FileName}"
                });
            }
        }

        if (strategy == ProductImportDuplicateStrategy.UpdateAllowedFields)
        {
            product.Name = row.Name.Trim();
            product.Brand = row.Brand?.Trim() ?? string.Empty;
            product.Unit = string.IsNullOrWhiteSpace(row.Unit) ? "Adet" : row.Unit.Trim();
            product.CategoryId = category.Id;
            product.IsActive = row.IsActive;
        }

        product.UpdatedAt = DateTime.UtcNow;
        job.UpdatedRows++;
        job.SuccessfulRows++;
        await db.SaveChangesAsync(cancellationToken);
    }

    private static IReadOnlyList<(string Code, string Message)> ValidateRow(ProductImportRowDto row, IReadOnlyDictionary<string, Category> categories, HashSet<string> seenBarcodes)
    {
        var errors = new List<(string Code, string Message)>();
        if (string.IsNullOrWhiteSpace(row.Barcode))
        {
            errors.Add(("BARCODE_REQUIRED", "Barkod zorunludur."));
        }
        else if (row.Barcode.Trim().Length > 64)
        {
            errors.Add(("BARCODE_TOO_LONG", "Barkod 64 karakteri aşamaz."));
        }
        else if (seenBarcodes.Contains(row.Barcode.Trim()))
        {
            errors.Add(("DUPLICATE_IN_FILE", "Dosya içinde aynı barkod tekrar ediyor."));
        }

        var rowBarcodes = GetBarcodes(row);
        foreach (var candidate in rowBarcodes.Skip(1))
        {
            if (seenBarcodes.Contains(candidate.Barcode))
                errors.Add(("DUPLICATE_IN_FILE", $"Dosya içinde barkod tekrar ediyor: {candidate.Barcode}"));
        }
        if (rowBarcodes.GroupBy(x => x.Barcode).Any(x => x.Count() > 1))
            errors.Add(("DUPLICATE_IN_ROW", "Aynı satırda aynı barkod birden fazla alanda kullanılmış."));
        if (!string.IsNullOrWhiteSpace(row.PackageBarcode) && row.PackageMultiplier is not > 1)
            errors.Add(("PACKAGE_MULTIPLIER_INVALID", "Paket barkodu için çarpan 1'den büyük olmalıdır."));

        if (string.IsNullOrWhiteSpace(row.Name))
        {
            errors.Add(("NAME_REQUIRED", "Ürün adı zorunludur."));
        }

        if (string.IsNullOrWhiteSpace(row.Category) || !categories.ContainsKey(row.Category.Trim()))
        {
            errors.Add(("CATEGORY_INVALID", "Kategori bulunamadı veya pasif."));
        }

        if (row.PurchasePrice < 0)
        {
            errors.Add(("PURCHASE_PRICE_INVALID", "Alış fiyatı negatif olamaz."));
        }

        if (row.SalePrice <= 0)
        {
            errors.Add(("SALE_PRICE_INVALID", "Satış fiyatı sıfırdan büyük olmalıdır."));
        }

        if (row.StockQuantity < 0)
        {
            errors.Add(("STOCK_INVALID", "Stok negatif olamaz."));
        }

        if (row.MinimumStockQuantity < 0)
        {
            errors.Add(("MIN_STOCK_INVALID", "Minimum stok negatif olamaz."));
        }

        return errors;
    }

    private async Task AddMissingBarcodesAsync(Product product, IReadOnlyList<ImportBarcode> barcodes, CancellationToken cancellationToken)
    {
        var existing = await db.ProductBarcodes.Where(x => x.ProductId == product.Id).Select(x => x.Barcode).ToListAsync(cancellationToken);
        var hasPrimary = await db.ProductBarcodes.AnyAsync(x => x.ProductId == product.Id && x.IsActive && x.IsPrimary, cancellationToken);
        foreach (var candidate in barcodes.Where(x => !existing.Contains(x.Barcode)))
        {
            db.ProductBarcodes.Add(new ProductBarcode
            {
                ProductId = product.Id,
                Barcode = candidate.Barcode,
                BarcodeType = candidate.Type,
                UnitMultiplier = candidate.Multiplier,
                IsPrimary = candidate.IsPrimary && !hasPrimary,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
            hasPrimary = hasPrimary || candidate.IsPrimary;
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private static IReadOnlyList<ImportBarcode> GetBarcodes(ProductImportRowDto row)
    {
        var values = new List<ImportBarcode>();
        Add(row.Barcode, BarcodeType.Retail, 1, true);
        Add(row.Barcode2, BarcodeType.Other, 1, false);
        Add(row.Barcode3, BarcodeType.Other, 1, false);
        Add(row.PackageBarcode, BarcodeType.Package, row.PackageMultiplier is > 1 ? row.PackageMultiplier.Value : 1, false);
        Add(row.SupplierBarcode, BarcodeType.Supplier, 1, false);
        return values;

        void Add(string? value, BarcodeType type, decimal multiplier, bool primary)
        {
            if (!string.IsNullOrWhiteSpace(value)) values.Add(new ImportBarcode(BarcodeNormalizer.Normalize(value), type, multiplier, primary));
        }
    }

    private sealed record ImportBarcode(string Barcode, BarcodeType Type, decimal Multiplier, bool IsPrimary);

    private static void AddError(ProductImportJob job, ProductImportRowDto row, string code, string message)
    {
        job.Errors.Add(new ProductImportError
        {
            RowNumber = row.RowNumber,
            Barcode = row.Barcode.Trim(),
            ProductName = row.Name.Trim(),
            ErrorCode = code,
            ErrorMessage = message
        });
    }

    private static ProductImportJobDto Map(ProductImportJob job) => new(
        job.Id,
        job.ImportKey,
        job.FileName,
        job.Status,
        job.TotalRows,
        job.SuccessfulRows,
        job.FailedRows,
        job.SkippedRows,
        job.UpdatedRows,
        job.CreatedAt,
        job.CompletedAt,
        job.Errors.Select(x => new ProductImportErrorDto(x.RowNumber, x.Barcode, x.ProductName, x.ErrorCode, x.ErrorMessage)).ToList());

    private static string Escape(string value)
    {
        return value.Contains(',') || value.Contains('"') || value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }
}
