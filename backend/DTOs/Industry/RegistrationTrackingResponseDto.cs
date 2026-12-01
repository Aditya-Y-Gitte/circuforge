using backend.Modules.Registration.Contracts;

namespace backend.DTOs.Industry;

/// <summary>
/// Represents the credential-scoped applicant tracking view. It intentionally
/// excludes applicant contact data, organization data, and internal remarks.
/// </summary>
public sealed class RegistrationTrackingResponseDto
{
    public string ApplicationReference { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public bool AccountReady { get; set; }

    public DateTime SubmittedAt { get; set; }

    public IReadOnlyList<RegistrationInformationRequestDto> InformationRequests
        { get; set; } = [];

    public IReadOnlyList<RegistrationApplicationHistoryItemDto> StatusHistory
        { get; set; } = [];
}
