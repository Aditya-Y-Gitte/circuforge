namespace backend.Modules.Registration.Contracts;

/// <summary>Safe metadata for a registration-application document.</summary>
public sealed class RegistrationApplicationDocumentDto
{
    public Guid Id { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ApplicantVisibleRemarks { get; set; }
    public Guid? ReplacesDocumentId { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}
