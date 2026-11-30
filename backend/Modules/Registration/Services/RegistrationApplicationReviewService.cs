using System.Text.Json;
using backend.Data;
using backend.DTOs.Common;
using backend.Modules.Registration.Contracts;
using backend.Models.Audit;
using backend.Models.Identity;
using backend.Models.Industries;
using backend.Models.Registration;
using backend.Modules.Identity;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;
using IndustryEntity = backend.Models.Industries.Industry;

namespace backend.Modules.Registration.Services;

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
    private readonly IRegistrationGovernmentNotificationService _notifications;
    private readonly ILogger<RegistrationApplicationReviewService> _logger;

    public RegistrationApplicationReviewService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        IRegistrationGovernmentNotificationService notifications,
        ILogger<RegistrationApplicationReviewService> logger)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IReadOnlyList<RegistrationApplicationQueueItemDto>>
        GetQueueAsync(PaginationRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var query = _db.RegistrationApplications
            .AsNoTracking()
            .Where(application =>
                !application.IsDeleted &&
                application.Status != RegistrationApplicationStatuses.Approved &&
                application.Status != RegistrationApplicationStatuses.Rejected &&
                application.Status != RegistrationApplicationStatuses.Withdrawn);

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = $"%{request.SearchTerm.Trim()}%";
            query = query.Where(application =>
                EF.Functions.ILike(application.CompanyName, search) ||
                EF.Functions.ILike(application.ApplicationReference, search));
        }

        return await query
            .OrderBy(application => application.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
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

        await _notifications.QueueReviewStartedAsync(
            application,
            _currentUser.UserId);

        await _db.SaveChangesAsync();
        _logger.LogInformation(
            "Government review started for registration application {RegistrationApplicationId}.",
            application.Id);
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

    /// <summary>
    /// Approves an application and atomically materializes its organization,
    /// initial plant, and primary contact. The application identifier is also
    /// used as the industry identifier, making a concurrent duplicate
    /// provisioning attempt fail at the database primary-key boundary.
    /// </summary>
    public async Task<RegistrationApplicationApprovalDto> ApproveAsync(
        Guid applicationId)
    {
        var application = await FindApplicationAsync(applicationId, tracking: true);

        if (application.Status == RegistrationApplicationStatuses.Approved)
        {
            return await GetExistingProvisioningAsync(application);
        }

        if (application.Status != RegistrationApplicationStatuses.UnderReview)
        {
            throw new InvalidOperationException(
                $"Only applications under review can be approved. Current status: {application.Status}.");
        }

        await EnsureOperationalIdentityAvailableAsync(application);

        var now = _clock.UtcNow;
        var currentUserId = _currentUser.UserId;
        var industry = new IndustryEntity
        {
            // This stable id is the idempotency key for application provisioning.
            Id = application.Id,
            CompanyName = application.CompanyName,
            RegistrationId = $"IND-{application.Id:N}".ToUpperInvariant(),
            GSTIN = application.GSTIN,
            CIN = application.CIN,
            Email = application.Email,
            Phone = application.Phone,
            Website = application.Website,
            RegisteredAddress = application.RegisteredAddress,
            FoundedYear = application.FoundedYear,
            EmployeeCount = application.EmployeeCount,
            Status = "Active",
            SectorId = application.SectorId,
            CreatedAt = now,
            CreatedByUserId = currentUserId,
            IsDeleted = false
        };
        var plant = new Plant
        {
            Id = Guid.NewGuid(),
            IndustryId = industry.Id,
            Name = application.PrimaryPlantName,
            PlantCode = application.PrimaryPlantCode,
            PlantType = application.PrimaryPlantType,
            Address = application.PrimaryPlantAddress,
            AnnualCapacity = application.PrimaryPlantAnnualCapacity,
            EmployeeCount = application.PrimaryPlantEmployeeCount,
            Latitude = application.PrimaryPlantLatitude,
            Longitude = application.PrimaryPlantLongitude,
            IsPrimary = true,
            Status = "Active",
            IsVerified = false,
            CreatedAt = now,
            CreatedByUserId = currentUserId,
            IsDeleted = false
        };
        var contact = new ContactPerson
        {
            Id = Guid.NewGuid(),
            IndustryId = industry.Id,
            FullName = application.PrimaryContactName,
            Designation = application.PrimaryContactDesignation,
            Email = application.PrimaryContactEmail,
            Phone = application.PrimaryContactPhone,
            IsPrimary = true,
            CreatedAt = now,
            CreatedByUserId = currentUserId,
            IsDeleted = false
        };
        User? applicantUser = null;
        UserRole? applicantRoleAssignment = null;
        if (!string.IsNullOrWhiteSpace(application.ApplicantPasswordHash))
        {
            var applicantEmail = application.PrimaryContactEmail
                .Trim()
                .ToLowerInvariant();
            if (await _db.Users.AsNoTracking().AnyAsync(user =>
                    user.Email.ToLower() == applicantEmail))
            {
                throw new InvalidOperationException(
                    "The primary contact email is already associated with an account.");
            }

            var adminRole = await _db.Roles.SingleOrDefaultAsync(role =>
                role.Name == AuthRoles.OrganizationAdmin &&
                role.IsActive &&
                !role.IsDeleted)
                ?? throw new InvalidOperationException(
                    $"The required role '{AuthRoles.OrganizationAdmin}' is not available.");

            var nameParts = application.PrimaryContactName.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            applicantUser = new User
            {
                Id = Guid.NewGuid(),
                IndustryId = industry.Id,
                FirstName = nameParts.FirstOrDefault() ?? "Administrator",
                LastName = nameParts.Length > 1
                    ? string.Join(' ', nameParts.Skip(1))
                    : string.Empty,
                Email = applicantEmail,
                Phone = application.PrimaryContactPhone,
                PasswordHash = application.ApplicantPasswordHash,
                IsActive = true,
                EmailVerified = false,
                CreatedAt = now,
                IsDeleted = false
            };
            applicantRoleAssignment = new UserRole
            {
                Id = Guid.NewGuid(),
                UserId = applicantUser.Id,
                RoleId = adminRole.Id,
                AssignedAt = now,
                AssignedByUserId = currentUserId,
                CreatedAt = now,
                IsDeleted = false
            };
            application.ApplicantPasswordHash = null;
            _db.Users.Add(applicantUser);
            _db.UserRoles.Add(applicantRoleAssignment);
        }

        Transition(
            application,
            RegistrationApplicationStatuses.Approved,
            applicantVisibleRemarks: null,
            now);
        application.ApprovedIndustryId = industry.Id;
        application.DecisionAt = now;

        _db.Industries.Add(industry);
        _db.Plants.Add(plant);
        _db.ContactPersons.Add(contact);
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = currentUserId,
            Module = "Registration",
            Action = "ApproveAndProvision",
            EntityName = nameof(RegistrationApplication),
            EntityId = application.Id,
            Description = "Registration application approved and operational records provisioned.",
            NewValuesJson = JsonSerializer.Serialize(new
            {
                IndustryId = industry.Id,
                PlantId = plant.Id,
                ContactPersonId = contact.Id,
                ApplicantUserId = applicantUser?.Id,
                ApplicantRoleAssignmentId = applicantRoleAssignment?.Id
            }),
            EventTimestamp = now,
            CreatedAt = now
        });
        await _notifications.QueueFacilityVerificationRequestedAsync(
            plant.Id,
            industry.CompanyName,
            plant.Name,
            currentUserId);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (Exception exception) when (
            exception is DbUpdateException or ArgumentException)
        {
            await transaction.RollbackAsync();

            // A simultaneous request can lose the race to insert the stable
            // industry idempotency key. PostgreSQL reports that as a
            // DbUpdateException; EF Core's in-memory provider uses
            // ArgumentException for the same duplicate-key condition. Only
            // convert that collision to a successful retry after confirming
            // the competing request committed this application's approval.
            _db.ChangeTracker.Clear();
            var concurrentlyApproved = await _db.RegistrationApplications
                .AsNoTracking()
                .SingleOrDefaultAsync(item =>
                    item.Id == applicationId && !item.IsDeleted);

            if (concurrentlyApproved?.Status ==
                    RegistrationApplicationStatuses.Approved &&
                concurrentlyApproved.ApprovedIndustryId.HasValue)
            {
                return await GetExistingProvisioningAsync(concurrentlyApproved);
            }

            if (exception is DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException(
                    "The registration application was decided by another request.",
                    exception);
            }

            throw;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        return ToApproval(industry, plant, contact, application.Id);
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
        application.ApplicantPasswordHash = null;
        application.DecisionAt = now;
        AddInternalRemarks(application.Id, request.InternalRemarks, now);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new InvalidOperationException(
                "The registration application was decided by another request.",
                exception);
        }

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
            .Include(application => application.InformationRequests)
            .SingleOrDefaultAsync(application =>
                application.Id == applicationId && !application.IsDeleted)
            ?? throw new KeyNotFoundException("Registration application was not found.");
    }

    private async Task EnsureOperationalIdentityAvailableAsync(
        RegistrationApplication application)
    {
        if (await _db.Industries.AsNoTracking().AnyAsync(industry =>
                industry.Id != application.Id &&
                !industry.IsDeleted &&
                industry.GSTIN == application.GSTIN))
        {
            throw new InvalidOperationException(
                "An operational industry already uses this GSTIN.");
        }

        if (await _db.Industries.AsNoTracking().AnyAsync(industry =>
                industry.Id != application.Id &&
                !industry.IsDeleted &&
                industry.CIN == application.CIN))
        {
            throw new InvalidOperationException(
                "An operational industry already uses this CIN.");
        }

        if (await _db.Plants.AsNoTracking().AnyAsync(plant =>
                plant.IndustryId != application.Id &&
                !plant.IsDeleted &&
                plant.PlantCode == application.PrimaryPlantCode))
        {
            throw new InvalidOperationException(
                "An operational plant already uses this plant code.");
        }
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

    private async Task<RegistrationApplicationApprovalDto>
        GetExistingProvisioningAsync(RegistrationApplication application)
    {
        if (!application.ApprovedIndustryId.HasValue)
        {
            throw new InvalidOperationException(
                "The approved registration application has no provisioned industry link.");
        }

        var industry = await _db.Industries
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.Id == application.ApprovedIndustryId.Value && !item.IsDeleted)
            ?? throw new InvalidOperationException(
                "The approved registration application references a missing industry.");
        var plant = await _db.Plants
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.IndustryId == industry.Id && item.IsPrimary && !item.IsDeleted)
            ?? throw new InvalidOperationException(
                "The approved registration application references no primary plant.");
        var contact = await _db.ContactPersons
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.IndustryId == industry.Id && item.IsPrimary && !item.IsDeleted)
            ?? throw new InvalidOperationException(
                "The approved registration application references no primary contact.");

        return ToApproval(industry, plant, contact, application.Id);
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
        DecisionAt = application.DecisionAt,
        InformationRequests = application.InformationRequests
            .Where(item => !item.IsDeleted)
            .OrderBy(item => item.CreatedAt)
            .Select(item => new RegistrationInformationRequestDto
            {
                Id = item.Id,
                RequestDetails = item.RequestDetails,
                Status = item.Status,
                ApplicantResponse = item.ApplicantResponse,
                RequestedAt = item.CreatedAt,
                RespondedAt = item.RespondedAt
            })
            .ToList()
    };

    private static RegistrationApplicationApprovalDto ToApproval(
        IndustryEntity industry,
        Plant plant,
        ContactPerson contact,
        Guid applicationId) => new()
    {
        RegistrationApplicationId = applicationId,
        IndustryId = industry.Id,
        PlantId = plant.Id,
        ContactPersonId = contact.Id,
        IndustryRegistrationId = industry.RegistrationId
    };
}
