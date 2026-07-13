namespace WebPos.Application.Dtos;

public sealed record CreateProductOnboardingSessionRequest(string Name);

public sealed record ProductOnboardingSessionDto(
    int Id,
    string Name,
    string Status,
    DateTime StartedAt,
    DateTime? CompletedAt,
    int TotalEntries);

public sealed record AddProductOnboardingEntryRequest(
    int? ProductId,
    string Barcode,
    decimal Quantity,
    decimal SalePrice,
    decimal UnitMultiplier = 1,
    string BarcodeType = "Retail");

public sealed record ProductOnboardingEntryDto(
    int Id,
    int? ProductId,
    string Barcode,
    decimal Quantity,
    decimal SalePrice,
    DateTime CreatedAt,
    decimal UnitMultiplier = 1,
    string BarcodeType = "Retail");
