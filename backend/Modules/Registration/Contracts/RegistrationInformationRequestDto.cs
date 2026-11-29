namespace backend.Modules.Registration.Contracts;

/// <summary>
/// Applicant-safe information-request conversation. Confidential reviewer
/// remarks and reviewer identity are deliberately excluded.
/// </summary>
public sealed class RegistrationInformationRequestDto
{
    public Guid Id { get; set; }

    public string RequestDetails { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? ApplicantResponse { get; set; }

    public DateTime RequestedAt { get; set; }

    public DateTime? RespondedAt { get; set; }
}
