using WebPos.Application.Common;

namespace WebPos.Application.Services;

public static class BarcodeNormalizer
{
    public static string Normalize(string? barcode)
    {
        var normalized = new string((barcode ?? string.Empty).Where(character => !char.IsWhiteSpace(character)).ToArray()).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalized)) throw new AppException("Barkod boş olamaz.");
        if (normalized.Length > 64) throw new AppException("Barkod 64 karakteri aşamaz.");
        return normalized;
    }
}
