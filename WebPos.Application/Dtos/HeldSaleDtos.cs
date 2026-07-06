using WebPos.Domain.Enums;

namespace WebPos.Application.Dtos;

public sealed record HoldSaleItemRequest(int ProductId, decimal Quantity);
public sealed record HoldSaleRequest(string? Note, IReadOnlyList<HoldSaleItemRequest> Items);

public sealed record HeldSaleItemDto(int ProductId, string ProductName, decimal Quantity, decimal CurrentStock, bool IsProductActive);

public sealed record HeldSaleDto(
    int Id,
    string HoldNumber,
    DateTime HeldAt,
    string? Note,
    HeldSaleStatus Status,
    IReadOnlyList<HeldSaleItemDto> Items);
