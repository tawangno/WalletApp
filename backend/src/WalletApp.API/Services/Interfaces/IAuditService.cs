namespace WalletApp.API.Services.Interfaces;

public interface IAuditService
{
    /// <summary>Enqueues an audit entry into the current DbContext — persisted by the caller's SaveChangesAsync.</summary>
    void Enqueue(Guid? userId, string action, string entityType, string entityId, string? correlationId = null);
}
