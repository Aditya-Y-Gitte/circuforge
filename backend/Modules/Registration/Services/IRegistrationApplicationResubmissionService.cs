using backend.Modules.Registration.Contracts;

namespace backend.Modules.Registration.Services;

/// <summary>Handles applicant resubmission after an information request.</summary>
public interface IRegistrationApplicationResubmissionService
{
    Task<RegistrationApplicationDetailDto> ResubmitAsync(
        ResubmitRegistrationApplicationDto request,
        CancellationToken cancellationToken = default);
}
