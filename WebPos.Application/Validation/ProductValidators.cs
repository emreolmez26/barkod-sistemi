using FluentValidation;
using WebPos.Application.Dtos;

namespace WebPos.Application.Validation;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Ürün adı boş olamaz.");
        RuleFor(x => x.Barcode).MaximumLength(64).WithMessage("Barkod 64 karakteri aşamaz.");
        RuleFor(x => x.Brand).MaximumLength(120).WithMessage("Marka 120 karakteri aşamaz.");
        RuleFor(x => x.Unit).MaximumLength(40).WithMessage("Birim 40 karakteri aşamaz.");
        RuleFor(x => x.PurchasePrice).GreaterThanOrEqualTo(0).WithMessage("Alış fiyatı negatif olamaz.");
        RuleFor(x => x.SalePrice).GreaterThan(0).WithMessage("Satış fiyatı sıfırdan büyük olmalıdır.");
        RuleFor(x => x.StockQuantity).GreaterThanOrEqualTo(0).WithMessage("Stok miktarı negatif olamaz.");
        RuleFor(x => x.MinimumStockQuantity).GreaterThanOrEqualTo(0).WithMessage("Minimum stok negatif olamaz.");
        RuleFor(x => x.CategoryId).GreaterThan(0).WithMessage("Kategori seçilmelidir.");
    }
}

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Ürün adı boş olamaz.");
        RuleFor(x => x.Barcode).MaximumLength(64).WithMessage("Barkod 64 karakteri aşamaz.");
        RuleFor(x => x.Brand).MaximumLength(120).WithMessage("Marka 120 karakteri aşamaz.");
        RuleFor(x => x.Unit).MaximumLength(40).WithMessage("Birim 40 karakteri aşamaz.");
        RuleFor(x => x.PurchasePrice).GreaterThanOrEqualTo(0).WithMessage("Alış fiyatı negatif olamaz.");
        RuleFor(x => x.SalePrice).GreaterThan(0).WithMessage("Satış fiyatı sıfırdan büyük olmalıdır.");
        RuleFor(x => x.StockQuantity).GreaterThanOrEqualTo(0).WithMessage("Stok miktarı negatif olamaz.");
        RuleFor(x => x.MinimumStockQuantity).GreaterThanOrEqualTo(0).WithMessage("Minimum stok negatif olamaz.");
        RuleFor(x => x.CategoryId).GreaterThan(0).WithMessage("Kategori seçilmelidir.");
    }
}
