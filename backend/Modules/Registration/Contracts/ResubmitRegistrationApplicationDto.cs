namespace backend.Modules.Registration.Contracts;

/// <summary>
/// Applicant response to outstanding information requests. Credentials are
/// supplied in the JSON body rather than a URL.
/// </summary>
public sealed class ResubmitRegistrationApplicationDto
{
    public string ApplicationReference { get; set; } = string.Empty;
    public string TrackingSecret { get; set; } = string.Empty;
    public List<RegistrationInformationRequestResponseDto> Responses { get; set; } = [];
}
