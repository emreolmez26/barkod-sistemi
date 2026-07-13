using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Domain.Entities;

namespace WebPos.Application.Services;

public sealed class IdempotencyService(IAppDbContext db, ICurrentUser currentUser)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<T> ExecuteAsync<T>(string operationType, string? key, Func<Task<T>> operation, Func<T, int?>? resourceId = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return await operation();
        }

        var normalizedKey = key.Trim();
        var existing = await db.IdempotencyRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.OperationType == operationType && x.Key == normalizedKey, cancellationToken);

        if (existing is not null)
        {
            return await ResolveExistingAsync<T>(existing, operationType, normalizedKey, cancellationToken);
        }

        try
        {
            db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                Key = normalizedKey,
                OperationType = operationType,
                UserId = currentUser.UserId,
                ResponseCode = 200,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(24)
            });
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (db is DbContext context)
            {
                context.ChangeTracker.Clear();
            }

            var duplicate = await db.IdempotencyRecords
                .AsNoTracking()
                .FirstAsync(x => x.OperationType == operationType && x.Key == normalizedKey, cancellationToken);
            return await ResolveExistingAsync<T>(duplicate, operationType, normalizedKey, cancellationToken);
        }

        var result = await operation();
        var record = await db.IdempotencyRecords
            .FirstAsync(x => x.OperationType == operationType && x.Key == normalizedKey, cancellationToken);
        record.IsCompleted = true;
        record.ResponseCode = 200;
        record.ResourceId = resourceId?.Invoke(result);
        record.ResponseJson = JsonSerializer.Serialize(result, JsonOptions);
        await db.SaveChangesAsync(cancellationToken);
        return result;
    }

    private async Task<T> ResolveExistingAsync<T>(IdempotencyRecord existing, string operationType, string normalizedKey, CancellationToken cancellationToken)
    {
        if (existing.IsCompleted && !string.IsNullOrWhiteSpace(existing.ResponseJson))
        {
            return JsonSerializer.Deserialize<T>(existing.ResponseJson, JsonOptions)!;
        }

        for (var attempt = 0; attempt < 10; attempt++)
        {
            await Task.Delay(100, cancellationToken);
            var latest = await db.IdempotencyRecords
                .AsNoTracking()
                .FirstAsync(x => x.OperationType == operationType && x.Key == normalizedKey, cancellationToken);
            if (latest.IsCompleted && !string.IsNullOrWhiteSpace(latest.ResponseJson))
            {
                return JsonSerializer.Deserialize<T>(latest.ResponseJson, JsonOptions)!;
            }
        }

        throw new AppException("Aynı işlem halen devam ediyor. Lütfen sonucu bekleyin.", 409);
    }
}
