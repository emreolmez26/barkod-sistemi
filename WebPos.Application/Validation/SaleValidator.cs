using FluentValidation;
using WebPos.Application.Dtos;
using WebPos.Domain.Enums;

namespace WebPos.Application.Validation;

public sealed class CreateSaleRequestValidator : AbstractValidator<CreateSaleRequest>
{
    public CreateSaleRequestValidator()
    {
        RuleFor(x => x.Items).NotEmpty().WithMessage("Sepet boş olamaz.");
        RuleFor(x => x.DiscountAmount).GreaterThanOrEqualTo(0).WithMessage("İndirim negatif olamaz.");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(x => x.ProductId).GreaterThan(0).WithMessage("Ürün seçilmelidir.");
            item.RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("Adet pozitif olmalıdır.");
        });
        RuleForEach(x => x.Payments).ChildRules(payment =>
        {
            payment.RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Ödeme tutarı pozitif olmalıdır.");
            payment.RuleFor(x => x.PaymentMethod).Must(x => x is PaymentMethod.Cash or PaymentMethod.Card or PaymentMethod.OnAccount).WithMessage("Ödeme kalemi nakit, kart veya cari olmalıdır.");
        });
    }
}
