using System.Security.Cryptography;
using System.Text;
using backend.Data;
using backend.Modules.Registration.Contracts;
using backend.Models.Registration;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Modules.Registration.Services;

/// <summary>
/// Moves an applicant's information response back into officer review while
/// retaining the original request and status history.
/// </summary>
public sealed class RegistrationApplicationResubmissionService
    : IRegistrationApplicationResubmissionService
{
    private readonly ApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IRegistrationGovernmentNotificationService _notifications;

    public RegistrationApplicationResubmissionService(
        ApplicationDbContext db,
        IDateTimeProvider clock,
        IRegistrationGovernmentNotificationService notifications)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _notifications = notifications
            ?? throw new ArgumentNullException(nameof(notifications));
    }

    public async Task<RegistrationApplicationDetailDto> ResubmitAsync(
        ResubmitRegistrationApplicationDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var application = await AuthenticateAsync(request, cancellationToken);

        if (!RegistrationApplicationStatusTransitions.CanTransition(
                application.Status,
                RegistrationApplicationStatuses.UnderReview))
        {
            throw new InvalidOperationException(
                $"Transition from {application.Status} to " +
                $"{RegistrationApplicationStatuses.UnderReview} is not allowed.");
        }

        var now = _clock.UtcNow;
        var requests = await _db.RegistrationInformationRequests
            .Where(item =>
                item.RegistrationApplicationId == application.Id &&
                item.Status == "OPEN" &&
                !item.IsDeleted)
            .ToListAsync(cancellationToken);
        var responses = request.Responses ?? [];
        if (requests.Count == 0 || responses.Count != requests.Count ||
            responses.Select(item => item.InformationRequestId).Distinct().Count() !=
            responses.Count ||
            responses.Any(item =>
                item.InformationRequestId == Guid.Empty ||
                string.IsNullOrWhiteSpace(item.ApplicantResponse)) ||
            responses.Any(item => !requests.Any(requestItem =>
                requestItem.Id == item.InformationRequestId)))
        {
            throw new ArgumentException(
                "A response is required for every outstanding information request.",
                nameof(request.Responses));
        }

        var responseByRequestId = responses.ToDictionary(
            item => item.InformationRequestId,
            item => Required(item.ApplicantResponse, nameof(item.ApplicantResponse)));
        foreach (var informationRequest in requests)
        {
            informationRequest.Status = "RESPONDED";
            informationRequest.ApplicantResponse = responseByRequestId[
                informationRequest.Id];
            informationRequest.RespondedAt = now;
            informationRequest.UpdatedAt = now;
        }

        var previousStatus = application.Status;
        application.Status = RegistrationApplicationStatuses.UnderReview;
        application.UpdatedAt = now;
        _db.RegistrationApplicationStatusHistory.Add(
            new RegistrationApplicationStatusHistory
            {
                Id = Guid.NewGuid(),
                RegistrationApplicationId = application.Id,
                PreviousStatus = previousStatus,
                NewStatus = RegistrationApplicationStatuses.UnderReview,
                CreatedAt = now
            });
        await _notifications.QueueInformationResubmittedAsync(
            application,
            cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return new RegistrationApplicationDetailDto
        {
            Id = application.Id,
            ApplicationReference = application.ApplicationReference,
            Status = application.Status,
            CompanyName = application.CompanyName,
            GSTIN = application.GSTIN,
            CIN = application.CIN,
            Email = application.Email,
            Phone = application.Phone,
            Website = application.Website,
            RegisteredAddress = application.RegisteredAddress,
            FoundedYear = application.FoundedYear,
            EmployeeCount = application.EmployeeCount,
            SectorId = application.SectorId,
            SectorName = application.Sector.Name,
            PrimaryPlantName = application.PrimaryPlantName,
            PrimaryPlantCode = application.PrimaryPlantCode,
            PrimaryPlantType = application.PrimaryPlantType,
            PrimaryPlantAddress = application.PrimaryPlantAddress,
            PrimaryPlantAnnualCapacity = application.PrimaryPlantAnnualCapacity,
            PrimaryPlantEmployeeCount = application.PrimaryPlantEmployeeCount,
            PrimaryPlantLatitude = application.PrimaryPlantLatitude,
            PrimaryPlantLongitude = application.PrimaryPlantLongitude,
            PrimaryContactName = application.PrimaryContactName,
            PrimaryContactDesignation = application.PrimaryContactDesignation,
            PrimaryContactEmail = application.PrimaryContactEmail,
            PrimaryContactPhone = application.PrimaryContactPhone,
            SubmittedAt = application.CreatedAt,
            ReviewStartedAt = application.ReviewStartedAt,
            DecisionAt = application.DecisionAt
        };
    }

    private async Task<RegistrationApplication> AuthenticateAsync(
        ResubmitRegistrationApplicationDto request,
        CancellationToken cancellationToken)
    {
        var reference = request.ApplicationReference?.Trim();
        if (string.IsNullOrWhiteSpace(reference) ||
            string.IsNullOrWhiteSpace(request.TrackingSecret))
        {
            throw NotFound();
        }

        var application = await _db.RegistrationApplications
            .Include(item => item.Sector)
            .SingleOrDefaultAsync(item =>
                item.ApplicationReference == reference && !item.IsDeleted,
                cancellationToken);
        var expectedHash = application?.TrackingSecretHash ?? new string('0', 64);
        var suppliedHash = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(request.TrackingSecret)));
        if (application is null || !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedHash),
                Encoding.UTF8.GetBytes(suppliedHash)))
        {
            throw NotFound();
        }

        return application;
    }

    private static string Required(string? value, string name) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException($"{name} is required.", name)
            : value.Trim();

    private static KeyNotFoundException NotFound() =>
        new("Registration application was not found.");
}
