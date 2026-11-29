namespace backend.Modules.Registration.Contracts;

/// <summary>
/// An immutable, applicant-visible registration status change.
/// </summary>
public sealed class RegistrationApplicationHistoryItemDto
{
    public Guid Id { get; set; }
    public string? PreviousStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? ApplicantVisibleRemarks { get; set; }
    public Guid? ChangedByUserId { get; set; }
    public DateTime ChangedAt { get; set; }
}
