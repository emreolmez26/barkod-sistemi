using WebPos.Domain.Enums;

namespace WebPos.Application.Dtos;

public sealed record CustomerQuery(
    string? Search = null,
    string? Code = null,
    string? Phone = null,
    bool? IsActive = null,
    bool? HasDebt = null,
    int Page = 1,
    int PageSize = 20);

public sealed record CustomerDto(
    int Id,
    string Code,
    string Name,
    CustomerType CustomerType,
    string? Phone,
    string? Email,
    string? TaxOffice,
    string? TaxNumber,
    string? Address,
    string? Notes,
    decimal? CreditLimit,
    bool IsActive,
    decimal CurrentBalance,
    decimal AvailableLimit);

public sealed record CreateCustomerRequest(
    string Code,
    string Name,
    CustomerType CustomerType,
    string? Phone,
    string? Email,
    string? TaxOffice,
    string? TaxNumber,
    string? Address,
    string? Notes,
    decimal? CreditLimit);

public sealed record UpdateCustomerRequest(
    string Code,
    string Name,
    CustomerType CustomerType,
    string? Phone,
    string? Email,
    string? TaxOffice,
    string? TaxNumber,
    string? Address,
    string? Notes,
    decimal? CreditLimit,
    bool IsActive);

public sealed record CustomerSummaryDto(
    int Id,
    string Code,
    string Name,
    decimal CurrentBalance,
    decimal TotalSales,
    decimal TotalCreditSales,
    decimal TotalCollections,
    decimal TotalRefunds,
    decimal OverdueBalance);

public sealed record CustomerDetailDto(
    CustomerDto Customer,
    CustomerSummaryDto Summary,
    IReadOnlyList<SaleDto> Sales,
    IReadOnlyList<CustomerCollectionDto> Collections,
    IReadOnlyList<CustomerTransactionDto> Transactions);

public sealed record CustomerTransactionDto(
    int Id,
    CustomerTransactionType TransactionType,
    decimal Debit,
    decimal Credit,
    decimal BalanceAfter,
    string ReferenceType,
    int? ReferenceId,
    string Description,
    DateTime? DueDate,
    DateTime CreatedAt);

public sealed record CustomerCollectionDto(
    int Id,
    int CustomerId,
    DateTime CollectionDate,
    CustomerCollectionMethod PaymentMethod,
    decimal Amount,
    string? ReferenceNumber,
    string? Description);

public sealed record CreateCustomerCollectionRequest(
    DateTime? CollectionDate,
    CustomerCollectionMethod PaymentMethod,
    decimal Amount,
    string? ReferenceNumber,
    string? Description);
