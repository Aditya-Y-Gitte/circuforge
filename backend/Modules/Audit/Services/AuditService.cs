using backend.Data;
using backend.Models.Audit;

namespace backend.Services.Audit;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _db;

    public AuditService(
        ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task LogAsync(
        string module,
        string action,
        string entityName,
        Guid? entityId,
        string description)
    {
        var audit = new AuditLog
        {
            Module = module,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Description = description,
            Severity = "Information",
            EventTimestamp = DateTime.UtcNow
        };

        _db.AuditLogs.Add(audit);

        await _db.SaveChangesAsync();
    }
}
