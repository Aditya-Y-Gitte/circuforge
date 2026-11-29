namespace backend.Services.Audit;

public interface IAuditService
{
    Task LogAsync(
        string module,
        string action,
        string entityName,
        Guid? entityId,
        string description);
}
