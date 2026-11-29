using backend.DTOs.Common;
using backend.Modules.Registration.Contracts;

namespace backend.Modules.Registration.Services;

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
