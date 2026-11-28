using System.Text.Json;
using backend.Data;
using backend.DTOs.Registration;
using backend.Models.Audit;
using backend.Models.Registration;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Government;

/// <summary>
/// Implements the government review lifecycle without provisioning an
/// operational organization.
/// </summary>
public sealed class RegistrationApplicationReviewService
    : IRegistrationApplicationReviewService
{
    private const string InternalRemarkAction = "RegistrationOfficerRemark";
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public RegistrationApplicationReviewService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<RegistrationApplicationQueueItemDto>>
        GetQueueAsync()
    {
        return await _db.RegistrationApplications
            .AsNoTracking()
            .Where(application =>
                !application.IsDeleted &&
                application.Status != RegistrationApplicationStatuses.Approved &&
                application.Status != RegistrationApplicationStatuses.Rejected &&
                application.Status != RegistrationApplicationStatuses.Withdrawn)
            .OrderBy(application => application.CreatedAt)
            .Select(application => new RegistrationApplicationQueueItemDto
            {
                Id = application.Id,
                ApplicationReference = application.ApplicationReference,
                CompanyName = application.CompanyName,
                SectorName = application.Sector.Name,
                Status = application.Status,
                SubmittedAt = application.CreatedAt,
                ReviewStartedAt = application.ReviewStartedAt
            })
            .ToListAsync();
    }

    public async Task<RegistrationApplicationDetailDto> GetDetailAsync(
        Guid applicationId)
    {
        var application = await FindApplicationAsync(applicationId, tracking: false);
        return ToDetail(application);
    }

    public async Task<RegistrationApplicationDetailDto> StartReviewAsync(
        Guid applicationId)
    {
        var application = await FindApplicationAsync(applicationId, tracking: true);
        var now = _clock.UtcNow;

        Transition(
            application,
            RegistrationApplicationStatuses.UnderReview,
            applicantVisibleRemarks: null,
            now);
        application.ReviewStartedAt = now;

        await _db.SaveChangesAsync();
        return ToDetail(application);
    }

    public async Task<RegistrationApplicationDetailDto> RequestInformationAsync(
        Guid applicationId,
        RequestRegistrationInformationDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var applicantMessage = Required(
            request.ApplicantVisibleMessage,
            nameof(request.ApplicantVisibleMessage));
        var application = await FindApplicationAsync(applicationId, tracking: true);
        var now = _clock.UtcNow;

        Transition(
            application,
            RegistrationApplicationStatuses.MoreInformationRequired,
            applicantMessage,
            now);
        _db.RegistrationInformationRequests.Add(
            new RegistrationInformationRequest
            {
                Id = Guid.NewGuid(),
                RegistrationApplicationId = application.Id,
                RequestDetails = applicantMessage,
                Status = "OPEN",
                RequestedByUserId = _currentUser.UserId,
                CreatedAt = now,
                CreatedByUserId = _currentUser.UserId
            });
        AddInternalRemarks(application.Id, request.InternalRemarks, now);

        await _db.SaveChangesAsync();
        return ToDetail(application);
    }

    public async Task<RegistrationApplicationDetailDto> RejectAsync(
        Guid applicationId,
        RejectRegistrationApplicationDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var applicantReason = Required(
            request.ApplicantVisibleReason,
            nameof(request.ApplicantVisibleReason));
        var application = await FindApplicationAsync(applicationId, tracking: true);
        var now = _clock.UtcNow;

        Transition(
            application,
            RegistrationApplicationStatuses.Rejected,
            applicantReason,
            now);
        application.DecisionAt = now;
        AddInternalRemarks(application.Id, request.InternalRemarks, now);

        await _db.SaveChangesAsync();
        return ToDetail(application);
    }

    public async Task<IReadOnlyList<RegistrationApplicationHistoryItemDto>>
        GetHistoryAsync(Guid applicationId)
    {
        _ = await FindApplicationAsync(applicationId, tracking: false);

        return await _db.RegistrationApplicationStatusHistory
            .AsNoTracking()
            .Where(history =>
                history.RegistrationApplicationId == applicationId &&
                !history.IsDeleted)
            .OrderBy(history => history.CreatedAt)
            .Select(history => new RegistrationApplicationHistoryItemDto
            {
                Id = history.Id,
                PreviousStatus = history.PreviousStatus,
                NewStatus = history.NewStatus,
                ApplicantVisibleRemarks = history.ApplicantVisibleRemarks,
                ChangedByUserId = history.ChangedByUserId,
                ChangedAt = history.CreatedAt
            })
            .ToListAsync();
    }

    private async Task<RegistrationApplication> FindApplicationAsync(
        Guid applicationId,
        bool tracking)
    {
        if (applicationId == Guid.Empty)
        {
            throw new ArgumentException(
                "Application identifier cannot be empty.",
                nameof(applicationId));
        }

        IQueryable<RegistrationApplication> query = _db.RegistrationApplications;
        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        return await query.Include(application => application.Sector)
            .SingleOrDefaultAsync(application =>
                application.Id == applicationId && !application.IsDeleted)
            ?? throw new KeyNotFoundException("Registration application was not found.");
    }

    private void Transition(
        RegistrationApplication application,
        string targetStatus,
        string? applicantVisibleRemarks,
        DateTime now)
    {
        if (!RegistrationApplicationStatusTransitions.CanTransition(
                application.Status,
                targetStatus))
        {
            throw new InvalidOperationException(
                $"Transition from {application.Status} to {targetStatus} is not allowed.");
        }

        var currentUserId = _currentUser.UserId;
        _db.RegistrationApplicationStatusHistory.Add(
            new RegistrationApplicationStatusHistory
            {
                Id = Guid.NewGuid(),
                RegistrationApplicationId = application.Id,
                PreviousStatus = application.Status,
                NewStatus = targetStatus,
                ApplicantVisibleRemarks = applicantVisibleRemarks,
                ChangedByUserId = currentUserId,
                CreatedAt = now
            });
        application.Status = targetStatus;
        application.UpdatedAt = now;
        application.UpdatedByUserId = currentUserId;
    }

    private void AddInternalRemarks(
        Guid applicationId,
        string? remarks,
        DateTime now)
    {
        if (string.IsNullOrWhiteSpace(remarks))
        {
            return;
        }

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = _currentUser.UserId,
            Module = "Registration",
            Action = InternalRemarkAction,
            EntityName = nameof(RegistrationApplication),
            EntityId = applicationId,
            Description = "Confidential registration-review remarks recorded.",
            NewValuesJson = JsonSerializer.Serialize(new
            {
                InternalRemarks = remarks.Trim()
            }),
            EventTimestamp = now,
            CreatedAt = now
        });
    }

    private static string Required(string? value, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{propertyName} is required.",
                propertyName);
        }

        return value.Trim();
    }

    private static RegistrationApplicationDetailDto ToDetail(
        RegistrationApplication application) => new()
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
