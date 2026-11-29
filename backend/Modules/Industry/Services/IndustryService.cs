using backend.Data;
using backend.DTOs.ContactPersons;
using backend.DTOs.ESGProfiles;
using backend.DTOs.Industry;
using backend.Models.Industries;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Industries;

/// <summary>Provides authenticated, industry-scoped company-profile operations.</summary>
public class IndustryService : IIndustryService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes the industry service.</summary>
    public IndustryService(ApplicationDbContext db, ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <inheritdoc />
    public Task<IndustryProfileDto> GetCurrentProfileAsync() =>
        BuildProfileAsync(GetCurrentIndustryId());

    /// <inheritdoc />
    public async Task<IndustryProfileDto> UpdateCurrentProfileAsync(
        UpdateIndustryProfileDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ValidateProfile(dto);
        var industryId = GetCurrentIndustryId();
        var now = _clock.UtcNow;
        var userId = _currentUser.UserId;
        var industry = await _db.Industries.FirstOrDefaultAsync(x =>
            x.Id == industryId && !x.IsDeleted)
            ?? throw new KeyNotFoundException(
                $"Industry with ID '{industryId}' was not found.");

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            industry.CompanyName = dto.CompanyName.Trim();
            industry.Email = dto.Email.Trim();
            industry.Phone = dto.Phone.Trim();
            industry.Website = Optional(dto.Website);
            industry.RegisteredAddress = dto.RegisteredAddress.Trim();
            industry.EmployeeCount = dto.EmployeeCount;
            industry.LogoUrl = Optional(dto.LogoUrl);
            industry.UpdatedAt = now;
            industry.UpdatedByUserId = userId;

            if (dto.PrimaryContact is not null)
                await UpsertPrimaryContactAsync(industryId, dto.PrimaryContact, now, userId);
            if (dto.ESGProfile is not null)
                await UpsertEsgAsync(industryId, dto.ESGProfile, now, userId);

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            throw new InvalidOperationException(
                "The company profile could not be updated.", ex);
        }

        return await BuildProfileAsync(industryId);
    }

    private async Task<IndustryProfileDto> BuildProfileAsync(Guid industryId)
    {
        var industry = await _db.Industries.AsNoTracking()
            .Where(x => x.Id == industryId && !x.IsDeleted)
            .Select(x => new IndustryProfileDto
            {
                OrganizationId = x.Id,
                CompanyName = x.CompanyName,
                RegistrationId = x.RegistrationId,
                GSTIN = x.GSTIN,
                CIN = x.CIN,
                Email = x.Email,
                Phone = x.Phone,
                Website = x.Website,
                RegisteredAddress = x.RegisteredAddress,
                FoundedYear = x.FoundedYear,
                EmployeeCount = x.EmployeeCount,
                LogoUrl = x.LogoUrl,
                Status = x.Status,
                SectorId = x.SectorId,
                SectorName = x.Sector.Name
            }).FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException(
                $"Industry with ID '{industryId}' was not found.");

        industry.PrimaryContact = await _db.ContactPersons.AsNoTracking()
            .Where(x => x.IndustryId == industryId && x.IsPrimary && !x.IsDeleted)
            .OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt)
            .Select(x => new ContactPersonDto
            {
                Id = x.Id,
                IndustryId = x.IndustryId,
                PlantId = x.PlantId,
                FullName = x.FullName,
                Designation = x.Designation,
                Email = x.Email,
                Phone = x.Phone,
                IsPrimary = x.IsPrimary
            }).FirstOrDefaultAsync();

        industry.ESGProfile = await _db.ESGProfiles.AsNoTracking()
            .Where(x => x.IndustryId == industryId && !x.IsDeleted)
            .OrderByDescending(x => x.ReportingYear)
            .ThenByDescending(x => x.UpdatedAt ?? x.CreatedAt)
            .Select(x => new ESGProfileDto
            {
                Id = x.Id,
                IndustryId = x.IndustryId,
                ReportingYear = x.ReportingYear,
                NetZeroTargetYear = x.NetZeroTargetYear,
                WasteRecoveryTarget = x.WasteRecoveryTarget,
                WasteRecoveryActual = x.WasteRecoveryActual,
                CarbonReductionTarget = x.CarbonReductionTarget,
                CarbonReductionActual = x.CarbonReductionActual,
                RenewableEnergyTarget = x.RenewableEnergyTarget,
                RenewableEnergyActual = x.RenewableEnergyActual,
                WaterRecyclingTarget = x.WaterRecyclingTarget,
                WaterRecyclingActual = x.WaterRecyclingActual,
                Remarks = x.Remarks
            }).FirstOrDefaultAsync();
        return industry;
    }

    private async Task UpsertPrimaryContactAsync(Guid industryId,
        UpdatePrimaryContactDto dto, DateTime now, Guid? userId)
    {
        Require(dto.FullName, nameof(dto.FullName));
        Require(dto.Designation, nameof(dto.Designation));
        Require(dto.Email, nameof(dto.Email));
        Require(dto.Phone, nameof(dto.Phone));
        var email = dto.Email.Trim();

        var duplicate = await _db.ContactPersons.AsNoTracking().AnyAsync(x =>
            x.IndustryId == industryId && !x.IsDeleted &&
            EF.Functions.ILike(x.Email, email) &&
            (!dto.ContactPersonId.HasValue || x.Id != dto.ContactPersonId.Value));
        if (duplicate)
            throw new InvalidOperationException(
                "Another active contact uses this email for the industry.");

        ContactPerson? contact = null;
        if (dto.ContactPersonId.HasValue)
            contact = await _db.ContactPersons.FirstOrDefaultAsync(x =>
                x.Id == dto.ContactPersonId.Value && x.IndustryId == industryId &&
                !x.IsDeleted) ?? throw new KeyNotFoundException(
                    "The selected contact was not found for the current industry.");

        var primaries = await _db.ContactPersons.Where(x =>
            x.IndustryId == industryId && x.IsPrimary && !x.IsDeleted &&
            (contact == null || x.Id != contact.Id)).ToListAsync();
        foreach (var existing in primaries)
        {
            existing.IsPrimary = false;
            existing.UpdatedAt = now;
            existing.UpdatedByUserId = userId;
        }

        if (contact is null)
        {
            contact = new ContactPerson
            {
                Id = Guid.NewGuid(),
                IndustryId = industryId,
                PlantId = null,
                FullName = dto.FullName.Trim(),
                Designation = dto.Designation.Trim(),
                Email = email,
                Phone = dto.Phone.Trim(),
                IsPrimary = true,
                CreatedAt = now,
                CreatedByUserId = userId,
                IsDeleted = false
            };
            await _db.ContactPersons.AddAsync(contact);
        }
        else
        {
            contact.FullName = dto.FullName.Trim();
            contact.Designation = dto.Designation.Trim();
            contact.Email = email;
            contact.Phone = dto.Phone.Trim();
            contact.IsPrimary = true;
            contact.UpdatedAt = now;
            contact.UpdatedByUserId = userId;
        }
    }

    private async Task UpsertEsgAsync(Guid industryId, UpdateESGProfileDto dto,
        DateTime now, Guid? userId)
    {
        ValidateEsg(dto);
        var profile = await _db.ESGProfiles.FirstOrDefaultAsync(x =>
            x.IndustryId == industryId && x.ReportingYear == dto.ReportingYear &&
            !x.IsDeleted);
        if (profile is null)
        {
            profile = new ESGProfile
            {
                Id = Guid.NewGuid(),
                IndustryId = industryId,
                ReportingYear = dto.ReportingYear,
                CreatedAt = now,
                CreatedByUserId = userId,
                IsDeleted = false
            };
            await _db.ESGProfiles.AddAsync(profile);
        }
        else
        {
            profile.UpdatedAt = now;
            profile.UpdatedByUserId = userId;
        }
        profile.NetZeroTargetYear = dto.NetZeroTargetYear;
        profile.WasteRecoveryTarget = dto.WasteRecoveryTarget;
        profile.WasteRecoveryActual = dto.WasteRecoveryActual;
        profile.CarbonReductionTarget = dto.CarbonReductionTarget;
        profile.CarbonReductionActual = dto.CarbonReductionActual;
        profile.RenewableEnergyTarget = dto.RenewableEnergyTarget;
        profile.RenewableEnergyActual = dto.RenewableEnergyActual;
        profile.WaterRecyclingTarget = dto.WaterRecyclingTarget;
        profile.WaterRecyclingActual = dto.WaterRecyclingActual;
        profile.Remarks = Optional(dto.Remarks);
    }

    private Guid GetCurrentIndustryId()
    {
        if (!_currentUser.IsAuthenticated)
            throw new UnauthorizedAccessException("The request is not authenticated.");
        return _currentUser.IndustryId is Guid id && id != Guid.Empty ? id :
            throw new UnauthorizedAccessException(
                "The current user is not associated with an industry.");
    }

    private void ValidateProfile(UpdateIndustryProfileDto dto)
    {
        Require(dto.CompanyName, nameof(dto.CompanyName));
        Require(dto.Email, nameof(dto.Email));
        Require(dto.Phone, nameof(dto.Phone));
        Require(dto.RegisteredAddress, nameof(dto.RegisteredAddress));
        if (dto.EmployeeCount < 0)
            throw new ArgumentOutOfRangeException(nameof(dto.EmployeeCount));
        if (dto.ESGProfile is not null) ValidateEsg(dto.ESGProfile);
    }

    private void ValidateEsg(UpdateESGProfileDto dto)
    {
        var maxYear = _clock.UtcNow.Year + 1;
        if (dto.ReportingYear < 2000 || dto.ReportingYear > maxYear)
            throw new ArgumentOutOfRangeException(nameof(dto.ReportingYear),
                $"Reporting year must be between 2000 and {maxYear}.");
        if (dto.NetZeroTargetYear.HasValue &&
            (dto.NetZeroTargetYear < dto.ReportingYear || dto.NetZeroTargetYear > 2100))
            throw new ArgumentOutOfRangeException(nameof(dto.NetZeroTargetYear));
        foreach (var pair in new Dictionary<string, decimal>
        {
            [nameof(dto.WasteRecoveryTarget)] = dto.WasteRecoveryTarget,
            [nameof(dto.WasteRecoveryActual)] = dto.WasteRecoveryActual,
            [nameof(dto.CarbonReductionTarget)] = dto.CarbonReductionTarget,
            [nameof(dto.CarbonReductionActual)] = dto.CarbonReductionActual,
            [nameof(dto.RenewableEnergyTarget)] = dto.RenewableEnergyTarget,
            [nameof(dto.RenewableEnergyActual)] = dto.RenewableEnergyActual,
            [nameof(dto.WaterRecyclingTarget)] = dto.WaterRecyclingTarget,
            [nameof(dto.WaterRecyclingActual)] = dto.WaterRecyclingActual
        })
            if (pair.Value < 0 || pair.Value > 100)
                throw new ArgumentOutOfRangeException(pair.Key,
                    $"{pair.Key} must be between 0 and 100.");
    }

    private static void Require(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} is required.", name);
    }
    private static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
