using backend.Models.Registration;

namespace backend.Modules.Registration.Services;

/// <summary>
/// Queues database-backed government-inbox notifications for registration
/// lifecycle events. Callers save the shared unit of work.
/// </summary>
public interface IRegistrationGovernmentNotificationService
{
    Task QueueApplicationSubmittedAsync(
        RegistrationApplication application,
        CancellationToken cancellationToken = default);

    Task QueueReviewStartedAsync(
        RegistrationApplication application,
        Guid? initiatedByUserId,
        CancellationToken cancellationToken = default);

    Task QueueInformationResubmittedAsync(
        RegistrationApplication application,
        CancellationToken cancellationToken = default);

    Task QueueFacilityVerificationRequestedAsync(
        Guid plantId,
        string organizationName,
        string plantName,
        Guid? initiatedByUserId,
        CancellationToken cancellationToken = default);
}
