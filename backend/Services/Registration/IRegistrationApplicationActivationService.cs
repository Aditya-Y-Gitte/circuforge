using backend.DTOs.Common;
using backend.DTOs.Registration;

namespace backend.Services.Registration;

/// <summary>
/// Establishes the first organization-administrator account for an approved
/// registration application.
/// </summary>
public interface IRegistrationApplicationActivationService
{
    Task<OperationResultDto> ActivateAsync(
        ActivateRegistrationApplicationDto request,
        CancellationToken cancellationToken = default);
}
