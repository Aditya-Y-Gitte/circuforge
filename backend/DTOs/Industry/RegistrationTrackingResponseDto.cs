namespace backend.DTOs.Industry;

/// <summary>
/// Represents the limited public tracking view of an application. It
/// intentionally excludes applicant contact and organization data.
/// </summary>
public sealed class RegistrationTrackingResponseDto
{
    public string ApplicationReference { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime SubmittedAt { get; set; }
}
