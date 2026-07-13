using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class SupplierService(IAppDbContext db, IUnitOfWork unitOfWork, ICurrentUser currentUser)
{
    public async Task<PagedResult<SupplierDto>> GetAsync(SupplierQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var suppliers = db.Suppliers.Include(x => x.Transactions).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            suppliers = suppliers.Where(x => x.Name.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Code))
        {
            var code = query.Code.Trim();
            suppliers = suppliers.Where(x => x.Code.Contains(code));
        }

        if (!string.IsNullOrWhiteSpace(query.Phone))
        {
            var phone = query.Phone.Trim();
            suppliers = suppliers.Where(x => x.Phone != null && x.Phone.Contains(phone));
        }

        if (query.IsActive is not null)
        {
            suppliers = suppliers.Where(x => x.IsActive == query.IsActive);
        }

        var total = await suppliers.CountAsync(cancellationToken);
        var items = await suppliers
            .OrderBy(x => x.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<SupplierDto>(items.Select(Map).ToList(), page, pageSize, total);
    }

    public async Task<IReadOnlyList<SupplierDto>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var suppliers = await db.Suppliers
            .Include(x => x.Transactions)
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return suppliers.Select(Map).ToList();
    }

    public async Task<SupplierDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var supplier = await db.Suppliers
            .Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Tedarikçi bulunamadı.", 404);

        var purchases = await db.Purchases
            .Include(x => x.Supplier)
            .Where(x => x.SupplierId == id)
            .OrderByDescending(x => x.PurchaseDate)
            .Take(100)
            .ToListAsync(cancellationToken);

        var payments = await db.SupplierPayments
            .Where(x => x.SupplierId == id)
            .OrderByDescending(x => x.PaymentDate)
            .Take(100)
            .Select(x => new SupplierPaymentDto(x.Id, x.SupplierId, x.PurchaseId, x.PaymentDate, x.PaymentMethod, x.Amount, x.ReferenceNumber, x.Description))
            .ToListAsync(cancellationToken);

        var transactions = supplier.Transactions
            .OrderByDescending(x => x.CreatedAt)
            .Take(150)
            .Select(MapTransaction)
            .ToList();

        var summary = new SupplierSummaryDto(
            supplier.Id,
            supplier.Code,
            supplier.Name,
            CurrentBalance(supplier),
            supplier.Transactions.Where(x => x.TransactionType == SupplierTransactionType.Purchase).Sum(x => x.Debit),
            supplier.Transactions.Where(x => x.TransactionType == SupplierTransactionType.Payment).Sum(x => x.Credit),
            supplier.Transactions.Where(x => x.TransactionType == SupplierTransactionType.PurchaseReturn).Sum(x => x.Credit));

        return new SupplierDetailDto(Map(supplier), summary, purchases.Select(PurchaseService.MapList).ToList(), payments, transactions);
    }

    public async Task<SupplierDto> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
        {
            throw new AppException("Kod ve tedarikçi adı zorunludur.");
        }

        await EnsureCodeUniqueAsync(request.Code, null, cancellationToken);
        var supplier = new Supplier
        {
            Code = request.Code.Trim(),
            Name = request.Name.Trim(),
            ContactPerson = EmptyToNull(request.ContactPerson),
            Phone = EmptyToNull(request.Phone),
            Email = EmptyToNull(request.Email),
            TaxOffice = EmptyToNull(request.TaxOffice),
            TaxNumber = EmptyToNull(request.TaxNumber),
            Address = EmptyToNull(request.Address),
            Notes = EmptyToNull(request.Notes),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync(cancellationToken);
        return await GetSupplierDtoAsync(supplier.Id, cancellationToken);
    }

    public async Task<SupplierDto> UpdateAsync(int id, UpdateSupplierRequest request, CancellationToken cancellationToken = default)
    {
        var supplier = await db.Suppliers.FindAsync([id], cancellationToken)
            ?? throw new AppException("Tedarikçi bulunamadı.", 404);

        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
        {
            throw new AppException("Kod ve tedarikçi adı zorunludur.");
        }

        await EnsureCodeUniqueAsync(request.Code, id, cancellationToken);
        supplier.Code = request.Code.Trim();
        supplier.Name = request.Name.Trim();
        supplier.ContactPerson = EmptyToNull(request.ContactPerson);
        supplier.Phone = EmptyToNull(request.Phone);
        supplier.Email = EmptyToNull(request.Email);
        supplier.TaxOffice = EmptyToNull(request.TaxOffice);
        supplier.TaxNumber = EmptyToNull(request.TaxNumber);
        supplier.Address = EmptyToNull(request.Address);
        supplier.Notes = EmptyToNull(request.Notes);
        supplier.IsActive = request.IsActive;
        supplier.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return await GetSupplierDtoAsync(supplier.Id, cancellationToken);
    }

    public async Task<SupplierPaymentDto> CreatePaymentAsync(int supplierId, CreateSupplierPaymentRequest request, CancellationToken cancellationToken = default)
    {
        SupplierPayment? created = null;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (request.Amount <= 0)
            {
                throw new AppException("Ödeme tutarı pozitif olmalıdır.");
            }

            var supplier = await db.Suppliers.FirstOrDefaultAsync(x => x.Id == supplierId && x.IsActive, cancellationToken)
                ?? throw new AppException("Aktif tedarikçi bulunamadı.");

            Purchase? purchase = null;
            if (request.PurchaseId is not null)
            {
                purchase = await db.Purchases.FirstOrDefaultAsync(x => x.Id == request.PurchaseId.Value && x.SupplierId == supplierId, cancellationToken)
                    ?? throw new AppException("Alış bulunamadı.");

                if (request.Amount > purchase.RemainingAmount)
                {
                    throw new AppException("Ödeme tutarı alış kalan borcundan büyük olamaz.");
                }

                ApplyPurchasePayment(purchase, request.Amount);
            }
            else
            {
                var balance = await GetCurrentBalanceAsync(supplierId, cancellationToken);
                if (request.Amount > balance)
                {
                    throw new AppException("Ödeme tutarı tedarikçi borcundan büyük olamaz.");
                }
            }

            var payment = new SupplierPayment
            {
                SupplierId = supplier.Id,
                PurchaseId = purchase?.Id,
                PaymentDate = request.PaymentDate?.Date ?? DateTime.UtcNow,
                PaymentMethod = request.PaymentMethod,
                Amount = request.Amount,
                ReferenceNumber = EmptyToNull(request.ReferenceNumber),
                Description = EmptyToNull(request.Description),
                UserId = currentUser.UserId,
                CreatedAt = DateTime.UtcNow
            };
            db.SupplierPayments.Add(payment);
            await db.SaveChangesAsync(cancellationToken);

            await AddSupplierTransactionAsync(
                supplier.Id,
                SupplierTransactionType.Payment,
                debit: 0,
                credit: request.Amount,
                nameof(SupplierPayment),
                payment.Id,
                request.Description ?? "Tedarikçi ödemesi",
                cancellationToken);

            if (request.PaymentMethod == SupplierPaymentMethod.Cash)
            {
                await AddCashOutAsync(request.Amount, $"Tedarikçi ödemesi {supplier.Name}", nameof(SupplierPayment), payment.Id, cancellationToken);
            }

            await db.SaveChangesAsync(cancellationToken);
            created = payment;
        }, cancellationToken);

        return new SupplierPaymentDto(created!.Id, created.SupplierId, created.PurchaseId, created.PaymentDate, created.PaymentMethod, created.Amount, created.ReferenceNumber, created.Description);
    }

    internal async Task AddSupplierTransactionAsync(int supplierId, SupplierTransactionType type, decimal debit, decimal credit, string referenceType, int? referenceId, string description, CancellationToken cancellationToken)
    {
        var balance = await GetCurrentBalanceAsync(supplierId, cancellationToken);
        var amount = debit > 0 ? debit : credit;
        db.SupplierTransactions.Add(new SupplierTransaction
        {
            SupplierId = supplierId,
            TransactionType = type,
            Amount = amount,
            Debit = debit,
            Credit = credit,
            BalanceAfter = balance + debit - credit,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            Description = description,
            UserId = currentUser.UserId,
            CreatedAt = DateTime.UtcNow
        });
    }

    internal async Task AddCashOutAsync(decimal amount, string description, string referenceType, int? referenceId, CancellationToken cancellationToken)
    {
        var session = await db.CashSessions
            .Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.UserId == currentUser.UserId && x.Status == CashSessionStatus.Open, cancellationToken)
            ?? throw new AppException("Nakit ödeme için açık kasa vardiyası bulunmalıdır.");

        session.Transactions.Add(new CashTransaction
        {
            Type = CashTransactionType.CashOut,
            Amount = amount,
            Description = description,
            UserId = currentUser.UserId,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            CreatedAt = DateTime.UtcNow
        });
    }

    private async Task<SupplierDto> GetSupplierDtoAsync(int id, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.Include(x => x.Transactions).FirstAsync(x => x.Id == id, cancellationToken);
        return Map(supplier);
    }

    private async Task EnsureCodeUniqueAsync(string code, int? excludedId, CancellationToken cancellationToken)
    {
        var normalized = code.Trim();
        var exists = await db.Suppliers.AnyAsync(x => x.Code == normalized && x.Id != excludedId, cancellationToken);
        if (exists)
        {
            throw new AppException("Tedarikçi kodu zaten kayıtlı.");
        }
    }

    private async Task<decimal> GetCurrentBalanceAsync(int supplierId, CancellationToken cancellationToken)
    {
        var totals = await db.SupplierTransactions
            .Where(x => x.SupplierId == supplierId)
            .GroupBy(x => x.SupplierId)
            .Select(x => new { Debit = x.Sum(i => i.Debit), Credit = x.Sum(i => i.Credit) })
            .FirstOrDefaultAsync(cancellationToken);
        return totals is null ? 0 : totals.Debit - totals.Credit;
    }

    private static void ApplyPurchasePayment(Purchase purchase, decimal amount)
    {
        purchase.PaidAmount += amount;
        purchase.RemainingAmount = Math.Max(0, purchase.TotalAmount - purchase.PaidAmount);
        purchase.PaymentStatus = purchase.RemainingAmount == 0
            ? PurchasePaymentStatus.Paid
            : PurchasePaymentStatus.PartiallyPaid;
    }

    private static SupplierDto Map(Supplier supplier)
    {
        return new SupplierDto(
            supplier.Id,
            supplier.Code,
            supplier.Name,
            supplier.ContactPerson,
            supplier.Phone,
            supplier.Email,
            supplier.TaxOffice,
            supplier.TaxNumber,
            supplier.Address,
            supplier.Notes,
            supplier.IsActive,
            CurrentBalance(supplier));
    }

    private static decimal CurrentBalance(Supplier supplier)
    {
        return supplier.Transactions.Sum(x => x.Debit - x.Credit);
    }

    private static SupplierTransactionDto MapTransaction(SupplierTransaction transaction)
    {
        return new SupplierTransactionDto(transaction.Id, transaction.TransactionType, transaction.Debit, transaction.Credit, transaction.BalanceAfter, transaction.ReferenceType, transaction.ReferenceId, transaction.Description, transaction.CreatedAt);
    }

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
