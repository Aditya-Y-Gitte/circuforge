namespace backend.Modules.Registration.Contracts;

/// <summary>
/// Separates the message delivered to an applicant from confidential officer
/// notes, which are retained only in the internal audit trail.
/// </summary>
public sealed class RequestRegistrationInformationDto
{
    public string ApplicantVisibleMessage { get; set; } = string.Empty;
    public string? InternalRemarks { get; set; }
}
