using backend.Data;
using backend.Enums;
using backend.Models.Notifications;
using backend.Models.Registration;
using backend.Modules.Identity;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Modules.Registration.Services;

/// <summary>
/// Adds registration lifecycle events to each active government user's
/// database-backed notification inbox. This service deliberately performs no
/// external delivery and leaves persistence to the caller's unit of work.
/// </summary>
public sealed class RegistrationGovernmentNotificationService
    : IRegistrationGovernmentNotificationService
{
    public const string Category = "Registration";
    private readonly ApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<RegistrationGovernmentNotificationService> _logger;

    public RegistrationGovernmentNotificationService(
        ApplicationDbContext db,
        IDateTimeProvider clock,
        ILogger<RegistrationGovernmentNotificationService> logger)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task QueueApplicationSubmittedAsync(
        RegistrationApplication application,
        CancellationToken cancellationToken = default) =>
        QueueForGovernmentUsersAsync(
            application,
            title: "New registration application submitted",
            message: "A registration application is ready for government review.",
            priority: "High",
            initiatedByUserId: null,
            cancellationToken);

    public Task QueueReviewStartedAsync(
        RegistrationApplication application,
        Guid? initiatedByUserId,
        CancellationToken cancellationToken = default) =>
        QueueForGovernmentUsersAsync(
            application,
            title: "Registration application review started",
            message: "A registration application is now under review.",
            priority: "Normal",
            initiatedByUserId,
            cancellationToken);

    public Task QueueInformationResubmittedAsync(
        RegistrationApplication application,
        CancellationToken cancellationToken = default) =>
        QueueForGovernmentUsersAsync(
            application,
            title: "Registration information resubmitted",
            message: "An applicant has resubmitted requested registration information.",
            priority: "High",
            initiatedByUserId: null,
            cancellationToken);

    public async Task QueueFacilityVerificationRequestedAsync(
        Guid plantId,
        string organizationName,
        string plantName,
        Guid? initiatedByUserId,
        CancellationToken cancellationToken = default)
    {
        if (plantId == Guid.Empty)
        {
            throw new ArgumentException("Plant identifier cannot be empty.", nameof(plantId));
        }

        if (string.IsNullOrWhiteSpace(organizationName) ||
            string.IsNullOrWhiteSpace(plantName))
        {
            throw new ArgumentException(
                "Organization and plant names are required for facility verification.");
        }

        await QueueAsync(
            referenceId: plantId,
            referenceType: "Plant",
            actionUrl: null,
            title: "Facility verification requested",
            message: "A facility requires government verification.",
            organizationName: organizationName.Trim(),
            referenceNumber: plantName.Trim(),
            priority: "High",
            initiatedByUserId,
            cancellationToken);
    }

    private async Task QueueForGovernmentUsersAsync(
        RegistrationApplication application,
        string title,
        string message,
        string priority,
        Guid? initiatedByUserId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(application);

        await QueueAsync(
            referenceId: application.Id,
            referenceType: nameof(RegistrationApplication),
            actionUrl: $"/government/registration-applications/{application.Id}",
            title,
            message,
            organizationName: application.CompanyName,
            referenceNumber: application.ApplicationReference,
            priority,
            initiatedByUserId,
            cancellationToken);
    }

    private async Task QueueAsync(
        Guid referenceId,
        string referenceType,
        string? actionUrl,
        string title,
        string message,
        string organizationName,
        string referenceNumber,
        string priority,
        Guid? initiatedByUserId,
        CancellationToken cancellationToken)
    {
        var recipientIds = await _db.Users
            .AsNoTracking()
            .Where(user =>
                !user.IsDeleted &&
                user.IsActive &&
                user.UserRoles.Any(assignment =>
                    !assignment.IsDeleted &&
                    !assignment.Role.IsDeleted &&
                    assignment.Role.IsActive &&
                    (assignment.Role.Name == AuthRoles.GovernmentSuperAdmin ||
                     assignment.Role.Name == AuthRoles.GovernmentOfficer ||
                     assignment.Role.Name == AuthRoles.SuperAdmin ||
                     assignment.Role.Name == AuthRoles.GovernmentUser)))
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);

        if (recipientIds.Count == 0)
        {
            _logger.LogInformation(
                "Registration notification {RegistrationNotificationTitle} for reference {ReferenceId} had no active government recipients.",
                title,
                referenceId);
            return;
        }

        var now = _clock.UtcNow;
        var notifications = recipientIds.Select(recipientId => new Notification
        {
            Id = Guid.NewGuid(),
            UserId = recipientId,
            NotificationNumber = $"REG-NOT-{Guid.NewGuid():N}".ToUpperInvariant(),
            Category = Category,
            Title = title,
            Message = message,
            Severity = NotificationSeverity.Info,
            Priority = priority,
            ReferenceId = referenceId,
            ReferenceType = referenceType,
            ActionUrl = actionUrl,
            Channel = "InApp",
            CreatedAt = now,
            CreatedByUserId = initiatedByUserId,
            IsDeleted = false
        });

        _db.Notifications.AddRange(notifications);
        _logger.LogInformation(
            "Queued registration notification {RegistrationNotificationTitle} for {RecipientCount} government recipients with reference {ReferenceId}.",
            title,
            recipientIds.Count,
            referenceId);
    }
}
