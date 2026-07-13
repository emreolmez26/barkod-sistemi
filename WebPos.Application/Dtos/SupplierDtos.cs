using WebPos.Domain.Enums;

namespace WebPos.Application.Dtos;

public sealed record SupplierQuery(
    string? Search = null,
    string? Code = null,
    string? Phone = null,
    bool? IsActive = null,
    int Page = 1,
    int PageSize = 20);

public sealed record SupplierDto(
    int Id,
    string Code,
    string Name,
    string? ContactPerson,
    string? Phone,
    string? Email,
    string? TaxOffice,
    string? TaxNumber,
    string? Address,
    string? Notes,
    bool IsActive,
    decimal CurrentBalance);

public sealed record SupplierSummaryDto(
    int Id,
    string Code,
    string Name,
    decimal CurrentBalance,
    decimal TotalPurchases,
    decimal TotalPayments,
    decimal TotalReturns);

public sealed record SupplierDetailDto(
    SupplierDto Supplier,
    SupplierSummaryDto Summary,
    IReadOnlyList<PurchaseListDto> Purchases,
    IReadOnlyList<SupplierPaymentDto> Payments,
    IReadOnlyList<SupplierTransactionDto> Transactions);

public sealed record CreateSupplierRequest(
    string Code,
    string Name,
    string? ContactPerson,
    string? Phone,
    string? Email,
    string? TaxOffice,
    string? TaxNumber,
    string? Address,
    string? Notes);

public sealed record UpdateSupplierRequest(
    string Code,
    string Name,
    string? ContactPerson,
    string? Phone,
    string? Email,
    string? TaxOffice,
    string? TaxNumber,
    string? Address,
    string? Notes,
    bool IsActive);

public sealed record SupplierPaymentDto(
    int Id,
    int SupplierId,
    int? PurchaseId,
    DateTime PaymentDate,
    SupplierPaymentMethod PaymentMethod,
    decimal Amount,
    string? ReferenceNumber,
    string? Description);

public sealed record SupplierTransactionDto(
    int Id,
    SupplierTransactionType TransactionType,
    decimal Debit,
    decimal Credit,
    decimal BalanceAfter,
    string ReferenceType,
    int? ReferenceId,
    string Description,
    DateTime CreatedAt);

public sealed record CreateSupplierPaymentRequest(
    int? PurchaseId,
    DateTime? PaymentDate,
    SupplierPaymentMethod PaymentMethod,
    decimal Amount,
    string? ReferenceNumber,
    string? Description);
