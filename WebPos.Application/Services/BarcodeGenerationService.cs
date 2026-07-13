using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;

namespace WebPos.Application.Services;

public sealed class BarcodeGenerationService(IAppDbContext db, BarcodeOptions options)
{
    public async Task<string> GenerateAsync(CancellationToken cancellationToken = default)
    {
        var prefix = new string(options.InternalPrefix.Where(char.IsDigit).ToArray());
        if (prefix.Length is < 1 or > 11) throw new AppException("Dahili barkod prefix değeri 1-11 rakam olmalıdır.");

        for (var attempt = 0; attempt < 50; attempt++)
        {
            var randomLength = 12 - prefix.Length;
            var random = Random.Shared.NextInt64(0, Pow10(randomLength)).ToString($"D{randomLength}");
            var body = prefix + random;
            var barcode = body + CalculateEan13CheckDigit(body);
            var exists = await db.ProductBarcodes.AnyAsync(x => x.Barcode == barcode && x.IsActive, cancellationToken)
                || await db.Products.AnyAsync(x => x.Barcode == barcode, cancellationToken)
                || await db.CatalogProducts.AnyAsync(x => x.Barcode == barcode, cancellationToken);
            if (!exists) return barcode;
        }

        throw new AppException("Dahili barkod üretilemedi. Lütfen tekrar deneyin.", 409);
    }

    private static long Pow10(int power)
    {
        var value = 1L;
        for (var i = 0; i < power; i++) value *= 10;
        return value;
    }

    private static int CalculateEan13CheckDigit(string twelveDigits)
    {
        var sum = twelveDigits.Select((character, index) => (character - '0') * (index % 2 == 0 ? 1 : 3)).Sum();
        return (10 - sum % 10) % 10;
    }
}
