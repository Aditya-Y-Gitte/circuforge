using backend.DTOs.Registration;

namespace backend.Services.Registration;

/// <summary>Handles applicant resubmission after an information request.</summary>
public interface IRegistrationApplicationResubmissionService
{
    Task<RegistrationApplicationDetailDto> ResubmitAsync(
        ResubmitRegistrationApplicationDto request,
        CancellationToken cancellationToken = default);
}
