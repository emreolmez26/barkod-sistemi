using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;
using WebPos.Domain.Enums;

namespace WebPos.Application.Services;

public sealed class CashSessionService(IAppDbContext db, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<CashRegisterDto>> GetRegistersAsync(CancellationToken cancellationToken = default)
    {
        return await db.CashRegisters
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new CashRegisterDto(x.Id, x.Name, x.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<CashSessionDto?> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var session = await QuerySessions()
            .Where(x => x.UserId == currentUser.UserId && x.Status == CashSessionStatus.Open)
            .OrderByDescending(x => x.OpenedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return session is null ? null : Map(session);
    }

    public async Task<CashSessionDto> OpenAsync(OpenCashSessionRequest request, CancellationToken cancellationToken = default)
    {
        if (request.OpeningBalance < 0)
        {
            throw new AppException("Açılış bakiyesi negatif olamaz.");
        }

        var registerExists = await db.CashRegisters.AnyAsync(x => x.Id == request.CashRegisterId && x.IsActive, cancellationToken);
        if (!registerExists)
        {
            throw new AppException("Aktif kasa bulunamadı.");
        }

        var hasActive = await db.CashSessions.AnyAsync(x => x.UserId == currentUser.UserId && x.Status == CashSessionStatus.Open, cancellationToken);
        if (hasActive)
        {
            throw new AppException("Zaten açık kasa vardiyası var.");
        }

        var session = new CashSession
        {
            CashRegisterId = request.CashRegisterId,
            UserId = currentUser.UserId,
            OpeningBalance = request.OpeningBalance,
            OpenedAt = DateTime.UtcNow,
            Status = CashSessionStatus.Open
        };
        session.Transactions.Add(new CashTransaction
        {
            Type = CashTransactionType.Opening,
            Amount = request.OpeningBalance,
            Description = "Kasa açılışı",
            UserId = currentUser.UserId,
            CreatedAt = DateTime.UtcNow
        });

        db.CashSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return (await GetActiveAsync(cancellationToken))!;
    }

    public Task<CashSessionDto> CashInAsync(CashMovementRequest request, CancellationToken cancellationToken = default)
    {
        return AddManualTransactionAsync(CashTransactionType.CashIn, request, cancellationToken);
    }

    public Task<CashSessionDto> CashOutAsync(CashMovementRequest request, CancellationToken cancellationToken = default)
    {
        return AddManualTransactionAsync(CashTransactionType.CashOut, request, cancellationToken);
    }

    public async Task<CashSessionDto> CloseAsync(CloseCashSessionRequest request, CancellationToken cancellationToken = default)
    {
        var session = await QuerySessions()
            .Where(x => x.UserId == currentUser.UserId && x.Status == CashSessionStatus.Open)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new AppException("Açık kasa vardiyası bulunamadı.");

        var expected = CalculateExpected(session);
        session.ExpectedCash = expected;
        session.CountedCash = request.CountedCash;
        session.Difference = request.CountedCash - expected;
        session.ClosedAt = DateTime.UtcNow;
        session.Status = CashSessionStatus.Closed;

        session.Transactions.Add(new CashTransaction
        {
            Type = CashTransactionType.ClosingAdjustment,
            Amount = session.Difference.Value,
            Description = "Kasa kapanışı",
            UserId = currentUser.UserId,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
        return Map(session);
    }

    public static decimal CalculateExpected(CashSession session)
    {
        var cashSales = Sum(session, CashTransactionType.CashSale);
        var cashRefunds = Sum(session, CashTransactionType.CashRefund);
        var cashIn = Sum(session, CashTransactionType.CashIn);
        var cashOut = Sum(session, CashTransactionType.CashOut);
        return session.OpeningBalance + cashSales + cashIn - cashRefunds - cashOut;
    }

    private async Task<CashSessionDto> AddManualTransactionAsync(CashTransactionType type, CashMovementRequest request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
        {
            throw new AppException("Tutar pozitif olmalıdır.");
        }

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            throw new AppException("Açıklama zorunludur.");
        }

        var session = await db.CashSessions
            .Include(x => x.Transactions)
            .Include(x => x.CashRegister)
            .Include(x => x.User)
            .Where(x => x.UserId == currentUser.UserId && x.Status == CashSessionStatus.Open)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new AppException("Açık kasa vardiyası bulunamadı.");

        session.Transactions.Add(new CashTransaction
        {
            Type = type,
            Amount = request.Amount,
            Description = request.Description.Trim(),
            UserId = currentUser.UserId,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        return Map(session);
    }

    private IQueryable<CashSession> QuerySessions()
    {
        return db.CashSessions
            .Include(x => x.CashRegister)
            .Include(x => x.User)
            .Include(x => x.Transactions);
    }

    private static decimal Sum(CashSession session, CashTransactionType type)
    {
        return session.Transactions.Where(x => x.Type == type).Sum(x => x.Amount);
    }

    private static CashSessionDto Map(CashSession session)
    {
        var expected = session.ExpectedCash ?? CalculateExpected(session);
        return new CashSessionDto(
            session.Id,
            session.CashRegisterId,
            session.CashRegister?.Name ?? string.Empty,
            session.UserId,
            session.User?.FullName ?? string.Empty,
            session.OpenedAt,
            session.OpeningBalance,
            session.ClosedAt,
            expected,
            session.CountedCash,
            session.Difference,
            session.Status,
            Sum(session, CashTransactionType.CashSale),
            Sum(session, CashTransactionType.CashRefund),
            Sum(session, CashTransactionType.CashIn),
            Sum(session, CashTransactionType.CashOut),
            session.Transactions.OrderByDescending(x => x.CreatedAt).Select(x => new CashTransactionDto(x.Id, x.Type, x.Amount, x.Description, x.ReferenceType, x.ReferenceId, x.CreatedAt)).ToList());
    }
}
