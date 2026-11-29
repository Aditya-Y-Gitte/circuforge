namespace backend.Modules.Registration.Contracts;

/// <summary>Applicant response to one outstanding information request.</summary>
public sealed class RegistrationInformationRequestResponseDto
{
    public Guid InformationRequestId { get; set; }
    public string ApplicantResponse { get; set; } = string.Empty;
}
