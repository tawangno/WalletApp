using WalletApp.API.Data;
using WalletApp.API.Models.Entities;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Services;

/// <summary>
/// Adds AuditLog entries to the DbContext change tracker.
/// Entries are saved atomically by the caller's SaveChangesAsync — no separate DB round-trip.
/// </summary>
public class AuditService(AppDbContext db, IHttpContextAccessor http) : IAuditService
{
    public void Enqueue(Guid? userId, string action, string entityType, string entityId, string? correlationId = null)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            IpAddress = http.HttpContext?.Connection.RemoteIpAddress?.ToString(),
            CorrelationId = correlationId ?? http.HttpContext?.Items["CorrelationId"]?.ToString()
        });
    }
}
