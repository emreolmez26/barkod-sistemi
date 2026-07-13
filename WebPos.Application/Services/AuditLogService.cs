using System.Text.Json;
using WebPos.Application.Contracts;
using WebPos.Domain.Entities;

namespace WebPos.Application.Services;

public sealed class AuditLogService(IAppDbContext db, ICurrentUser? currentUser = null)
{
    public void Add(string eventType, string entityType, object entityId, object? details = null)
    {
        int? userId = null;
        try { userId = currentUser?.UserId; } catch (UnauthorizedAccessException) { }
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            EventType = eventType,
            EntityType = entityType,
            EntityId = entityId.ToString() ?? string.Empty,
            Details = details is null ? null : JsonSerializer.Serialize(details),
            CreatedAt = DateTime.UtcNow
        });
    }
}
