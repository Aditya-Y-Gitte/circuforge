namespace backend.Modules.Registration.Contracts;

/// <summary>
/// Separates the rejection explanation visible to an applicant from
/// confidential officer remarks.
/// </summary>
public sealed class RejectRegistrationApplicationDto
{
    public string ApplicantVisibleReason { get; set; } = string.Empty;
    public string? InternalRemarks { get; set; }
}
