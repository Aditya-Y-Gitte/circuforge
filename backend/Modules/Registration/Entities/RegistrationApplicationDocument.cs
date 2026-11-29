using backend.Models.Common;
using backend.Models.Identity;

namespace backend.Models.Registration;

/// <summary>
/// A file submitted in support of a pre-approval registration application.
/// This type is intentionally independent from operational industry documents.
/// </summary>
public sealed class RegistrationApplicationDocument : AuditableEntity
{
    public Guid RegistrationApplicationId { get; set; }
    public RegistrationApplication RegistrationApplication { get; set; } = null!;
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string Status { get; set; } = RegistrationApplicationDocumentStatuses.PendingReview;
    public string? ApplicantVisibleRemarks { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public User? ReviewedByUser { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public Guid? ReplacesDocumentId { get; set; }
    public RegistrationApplicationDocument? ReplacesDocument { get; set; }
    public ICollection<RegistrationApplicationDocument> Replacements { get; set; } =
        new List<RegistrationApplicationDocument>();
}
