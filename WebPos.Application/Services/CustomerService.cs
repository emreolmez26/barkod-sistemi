using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class CustomerService(IAppDbContext db, IUnitOfWork unitOfWork, ICurrentUser currentUser)
{
    public async Task<PagedResult<CustomerDto>> GetAsync(CustomerQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var customers = db.Customers.Include(x => x.Transactions).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            customers = customers.Where(x => x.Name.Contains(search) || (x.Phone != null && x.Phone.Contains(search)) || x.Code.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Code))
        {
            var code = query.Code.Trim();
            customers = customers.Where(x => x.Code.Contains(code));
        }

        if (!string.IsNullOrWhiteSpace(query.Phone))
        {
            var phone = query.Phone.Trim();
            customers = customers.Where(x => x.Phone != null && x.Phone.Contains(phone));
        }

        if (query.IsActive is not null)
        {
            customers = customers.Where(x => x.IsActive == query.IsActive);
        }

        var loaded = await customers.OrderBy(x => x.Name).ToListAsync(cancellationToken);
        if (query.HasDebt == true)
        {
            loaded = loaded.Where(x => CurrentBalance(x) > 0).ToList();
        }

        var total = loaded.Count;
        var items = loaded.Skip((page - 1) * pageSize).Take(pageSize).Select(Map).ToList();
        return new PagedResult<CustomerDto>(items, page, pageSize, total);
    }

    public async Task<IReadOnlyList<CustomerDto>> GetActiveAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        var customers = db.Customers.Include(x => x.Transactions).Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            customers = customers.Where(x => x.Name.Contains(term) || x.Code.Contains(term) || (x.Phone != null && x.Phone.Contains(term)));
        }

        return (await customers.OrderBy(x => x.Name).Take(50).ToListAsync(cancellationToken)).Select(Map).ToList();
    }

    public async Task<CustomerDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await db.Customers
            .Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Müşteri bulunamadı.", 404);

        var sales = await db.Sales
            .Include(x => x.Customer)
            .Include(x => x.User)
            .Include(x => x.Items)
            .Include(x => x.Payments)
            .Include(x => x.Refunds).ThenInclude(x => x.Items).ThenInclude(x => x.SaleItem)
            .Include(x => x.Refunds).ThenInclude(x => x.Payments)
            .Where(x => x.CustomerId == id)
            .OrderByDescending(x => x.SaleDate)
            .Take(100)
            .ToListAsync(cancellationToken);

        var collections = await db.CustomerCollections
            .Where(x => x.CustomerId == id)
            .OrderByDescending(x => x.CollectionDate)
            .Take(100)
            .Select(x => new CustomerCollectionDto(x.Id, x.CustomerId, x.CollectionDate, x.PaymentMethod, x.Amount, x.ReferenceNumber, x.Description))
            .ToListAsync(cancellationToken);

        var transactions = customer.Transactions.OrderByDescending(x => x.CreatedAt).Take(200).Select(MapTransaction).ToList();
        var summary = new CustomerSummaryDto(
            customer.Id,
            customer.Code,
            customer.Name,
            CurrentBalance(customer),
            sales.Sum(x => x.TotalAmount),
            customer.Transactions.Where(x => x.TransactionType == CustomerTransactionType.CreditSale).Sum(x => x.Debit),
            customer.Transactions.Where(x => x.TransactionType == CustomerTransactionType.Collection).Sum(x => x.Credit),
            customer.Transactions.Where(x => x.TransactionType == CustomerTransactionType.SaleRefund).Sum(x => x.Credit),
            customer.Transactions.Where(x => x.DueDate != null && x.DueDate.Value.Date < DateTime.Today).Sum(x => x.Debit - x.Credit));

        return new CustomerDetailDto(Map(customer), summary, sales.Select(SaleService.Map).ToList(), collections, transactions);
    }

    public async Task<CustomerDto> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
        {
            throw new AppException("Kod ve müşteri adı zorunludur.");
        }

        await EnsureCodeUniqueAsync(request.Code, null, cancellationToken);
        var customer = new Customer
        {
            Code = request.Code.Trim(),
            Name = request.Name.Trim(),
            CustomerType = request.CustomerType,
            Phone = EmptyToNull(request.Phone),
            Email = EmptyToNull(request.Email),
            TaxOffice = EmptyToNull(request.TaxOffice),
            TaxNumber = EmptyToNull(request.TaxNumber),
            Address = EmptyToNull(request.Address),
            Notes = EmptyToNull(request.Notes),
            CreditLimit = request.CreditLimit,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        return await GetDtoAsync(customer.Id, cancellationToken);
    }

    public async Task<CustomerDto> UpdateAsync(int id, UpdateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var customer = await db.Customers.FindAsync([id], cancellationToken) ?? throw new AppException("Müşteri bulunamadı.", 404);
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
        {
            throw new AppException("Kod ve müşteri adı zorunludur.");
        }

        await EnsureCodeUniqueAsync(request.Code, id, cancellationToken);
        customer.Code = request.Code.Trim();
        customer.Name = request.Name.Trim();
        customer.CustomerType = request.CustomerType;
        customer.Phone = EmptyToNull(request.Phone);
        customer.Email = EmptyToNull(request.Email);
        customer.TaxOffice = EmptyToNull(request.TaxOffice);
        customer.TaxNumber = EmptyToNull(request.TaxNumber);
        customer.Address = EmptyToNull(request.Address);
        customer.Notes = EmptyToNull(request.Notes);
        customer.CreditLimit = request.CreditLimit;
        customer.IsActive = request.IsActive;
        customer.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await GetDtoAsync(id, cancellationToken);
    }

    public async Task<CustomerCollectionDto> CreateCollectionAsync(int customerId, CreateCustomerCollectionRequest request, CancellationToken cancellationToken = default)
    {
        CustomerCollection? created = null;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (request.Amount <= 0)
            {
                throw new AppException("Tahsilat tutarı pozitif olmalıdır.");
            }

            var customer = await db.Customers.FirstOrDefaultAsync(x => x.Id == customerId && x.IsActive, cancellationToken)
                ?? throw new AppException("Aktif müşteri bulunamadı.");
            var balance = await GetCurrentBalanceAsync(customer.Id, cancellationToken);
            if (request.Amount > balance)
            {
                throw new AppException("Tahsilat tutarı müşteri borcundan büyük olamaz.");
            }

            var collection = new CustomerCollection
            {
                CustomerId = customer.Id,
                CollectionDate = request.CollectionDate?.Date ?? DateTime.UtcNow,
                PaymentMethod = request.PaymentMethod,
                Amount = request.Amount,
                ReferenceNumber = EmptyToNull(request.ReferenceNumber),
                Description = EmptyToNull(request.Description),
                UserId = currentUser.UserId,
                CreatedAt = DateTime.UtcNow
            };
            db.CustomerCollections.Add(collection);
            await db.SaveChangesAsync(cancellationToken);

            await AddCustomerTransactionAsync(customer.Id, CustomerTransactionType.Collection, 0, request.Amount, nameof(CustomerCollection), collection.Id, request.Description ?? "Müşteri tahsilatı", null, cancellationToken);

            if (request.PaymentMethod == CustomerCollectionMethod.Cash)
            {
                var session = await db.CashSessions.Include(x => x.Transactions)
                    .FirstOrDefaultAsync(x => x.UserId == currentUser.UserId && x.Status == CashSessionStatus.Open, cancellationToken)
                    ?? throw new AppException("Nakit tahsilat için açık kasa vardiyası bulunmalıdır.");
                collection.CashSessionId = session.Id;
                session.Transactions.Add(new CashTransaction
                {
                    Type = CashTransactionType.CashIn,
                    Amount = request.Amount,
                    Description = $"Müşteri tahsilatı {customer.Name}",
                    UserId = currentUser.UserId,
                    ReferenceType = nameof(CustomerCollection),
                    ReferenceId = collection.Id,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await db.SaveChangesAsync(cancellationToken);
            created = collection;
        }, cancellationToken);

        return new CustomerCollectionDto(created!.Id, created.CustomerId, created.CollectionDate, created.PaymentMethod, created.Amount, created.ReferenceNumber, created.Description);
    }

    internal async Task<Customer> GetActiveCustomerAsync(int customerId, CancellationToken cancellationToken)
    {
        return await db.Customers.FirstOrDefaultAsync(x => x.Id == customerId && x.IsActive, cancellationToken)
            ?? throw new AppException("Aktif müşteri bulunamadı.");
    }

    internal async Task EnsureCreditLimitAsync(Customer customer, decimal newCreditAmount, CancellationToken cancellationToken)
    {
        if (customer.CreditLimit is null)
        {
            return;
        }

        var balance = await GetCurrentBalanceAsync(customer.Id, cancellationToken);
        var available = customer.CreditLimit.Value - balance;
        if (newCreditAmount > available)
        {
            throw new AppException($"Müşteri kredi limiti yetersiz. Kullanılabilir limit: ₺{available:N2}");
        }
    }

    internal async Task AddCustomerTransactionAsync(int customerId, CustomerTransactionType type, decimal debit, decimal credit, string referenceType, int? referenceId, string description, DateTime? dueDate, CancellationToken cancellationToken)
    {
        var balance = await GetCurrentBalanceAsync(customerId, cancellationToken);
        db.CustomerTransactions.Add(new CustomerTransaction
        {
            CustomerId = customerId,
            TransactionType = type,
            Debit = debit,
            Credit = credit,
            BalanceAfter = balance + debit - credit,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            Description = description,
            DueDate = dueDate,
            UserId = currentUser.UserId,
            CreatedAt = DateTime.UtcNow
        });
    }

    internal async Task<decimal> GetCurrentBalanceAsync(int customerId, CancellationToken cancellationToken)
    {
        var totals = await db.CustomerTransactions
            .Where(x => x.CustomerId == customerId)
            .GroupBy(x => x.CustomerId)
            .Select(x => new { Debit = x.Sum(i => i.Debit), Credit = x.Sum(i => i.Credit) })
            .FirstOrDefaultAsync(cancellationToken);
        return totals is null ? 0 : totals.Debit - totals.Credit;
    }

    private async Task<CustomerDto> GetDtoAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.Include(x => x.Transactions).FirstAsync(x => x.Id == id, cancellationToken);
        return Map(customer);
    }

    private async Task EnsureCodeUniqueAsync(string code, int? excludedId, CancellationToken cancellationToken)
    {
        var normalized = code.Trim();
        if (await db.Customers.AnyAsync(x => x.Code == normalized && x.Id != excludedId, cancellationToken))
        {
            throw new AppException("Müşteri kodu zaten kayıtlı.");
        }
    }

    public static CustomerDto Map(Customer customer)
    {
        var balance = CurrentBalance(customer);
        return new CustomerDto(
            customer.Id,
            customer.Code,
            customer.Name,
            customer.CustomerType,
            customer.Phone,
            customer.Email,
            customer.TaxOffice,
            customer.TaxNumber,
            customer.Address,
            customer.Notes,
            customer.CreditLimit,
            customer.IsActive,
            balance,
            customer.CreditLimit is null ? 0 : customer.CreditLimit.Value - balance);
    }

    private static decimal CurrentBalance(Customer customer) => customer.Transactions.Sum(x => x.Debit - x.Credit);

    private static CustomerTransactionDto MapTransaction(CustomerTransaction transaction)
    {
        return new CustomerTransactionDto(transaction.Id, transaction.TransactionType, transaction.Debit, transaction.Credit, transaction.BalanceAfter, transaction.ReferenceType, transaction.ReferenceId, transaction.Description, transaction.DueDate, transaction.CreatedAt);
    }

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
