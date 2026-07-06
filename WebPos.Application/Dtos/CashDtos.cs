using WebPos.Domain.Enums;

namespace WebPos.Application.Dtos;

public sealed record CashRegisterDto(int Id, string Name, bool IsActive);

public sealed record CashTransactionDto(
    int Id,
    CashTransactionType Type,
    decimal Amount,
    string Description,
    string? ReferenceType,
    int? ReferenceId,
    DateTime CreatedAt);

public sealed record CashSessionDto(
    int Id,
    int CashRegisterId,
    string CashRegisterName,
    int UserId,
    string UserFullName,
    DateTime OpenedAt,
    decimal OpeningBalance,
    DateTime? ClosedAt,
    decimal ExpectedCash,
    decimal? CountedCash,
    decimal? Difference,
    CashSessionStatus Status,
    decimal CashSales,
    decimal CashRefunds,
    decimal CashIn,
    decimal CashOut,
    IReadOnlyList<CashTransactionDto> Transactions);

public sealed record OpenCashSessionRequest(int CashRegisterId, decimal OpeningBalance);
public sealed record CloseCashSessionRequest(decimal CountedCash);
public sealed record CashMovementRequest(decimal Amount, string Description);
