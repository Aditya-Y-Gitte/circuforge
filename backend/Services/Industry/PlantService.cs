using backend.Data;
using backend.DTOs.Plants;
using backend.Models.Industries;
using backend.Models.Masters;
using backend.Modules.Registration.Services;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;
using IndustryEntity = backend.Models.Industries.Industry;

namespace backend.Services.Industries;

/// <summary>Provides plant operations scoped to the authenticated industry.</summary>
public class PlantService : IPlantService
{
    private static readonly string[] Statuses =
    {
        PlantStatuses.Active,
        PlantStatuses.Inactive,
        PlantStatuses.Maintenance,
        PlantStatuses.Closed
    };
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IRegistrationGovernmentNotificationService _notifications;

    /// <summary>Initializes the plant service.</summary>
    public PlantService(ApplicationDbContext db, ICurrentUserService currentUser,
        IDateTimeProvider clock,
        IRegistrationGovernmentNotificationService notifications)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _notifications = notifications
            ?? throw new ArgumentNullException(nameof(notifications));
    }

    /// <inheritdoc />
    public async Task<List<PlantDto>> GetCurrentIndustryPlantsAsync(
        CancellationToken cancellationToken = default)
    {
        var industryId = await GetExistingIndustryIdAsync(cancellationToken);
        return await _db.Plants.AsNoTracking()
            .Where(x => x.IndustryId == industryId && !x.IsDeleted)
            .OrderByDescending(x => x.IsPrimary).ThenBy(x => x.Name)
            .Select(x => new PlantDto
            {
                Id = x.Id,
                IndustryId = x.IndustryId,
                Name = x.Name,
                PlantCode = x.PlantCode,
                PlantType = x.PlantType,
                Address = x.Address,
                LocationId = x.LocationId,
                State = x.Location == null ? "Unspecified" : x.Location.State,
                Latitude = x.Latitude,
                Longitude = x.Longitude,
                AnnualCapacity = x.AnnualCapacity,
                EmployeeCount = x.EmployeeCount,
                IsPrimary = x.IsPrimary,
                Status = x.Status,
                IsVerified = x.IsVerified,
                VerifiedAt = x.VerifiedAt
            }).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PlantDto> CreateForCurrentIndustryAsync(
        CreatePlantDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        Validate(dto.Name, dto.PlantType, dto.Address, dto.AnnualCapacity,
            dto.EmployeeCount, dto.Latitude, dto.Longitude);
        Require(dto.PlantCode, nameof(dto.PlantCode));
        var industry = await GetActiveIndustryAsync(cancellationToken);
        var industryId = industry.Id;
        var location = await GetLocationAsync(dto.LocationId, cancellationToken);
        var code = dto.PlantCode.Trim().ToUpperInvariant();
        if (await _db.Plants.AsNoTracking().AnyAsync(x =>
            !x.IsDeleted && x.PlantCode.ToUpper() == code,
            cancellationToken))
            throw new InvalidOperationException(
                "An active plant already exists with this plant code.");
        var now = _clock.UtcNow;
        var plant = new Plant
        {
            Id = Guid.NewGuid(),
            IndustryId = industryId,
            Name = dto.Name.Trim(),
            PlantCode = code,
            PlantType = dto.PlantType.Trim(),
            Address = dto.Address.Trim(),
            LocationId = location?.Id,
            Location = location,
            AnnualCapacity = dto.AnnualCapacity,
            EmployeeCount = dto.EmployeeCount,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            IsPrimary = dto.IsPrimary,
            Status = PlantStatuses.Active,
            IsVerified = false,
            CreatedAt = now,
            CreatedByUserId = _currentUser.UserId,
            IsDeleted = false
        };
        await using var tx =
            await _db.Database.BeginTransactionAsync(cancellationToken);
        if (plant.IsPrimary)
        {
            await DemoteOtherPrimaries(
                industryId,
                null,
                now,
                cancellationToken);
        }

        await _db.Plants.AddAsync(plant, cancellationToken);
        await _notifications.QueueFacilityVerificationRequestedAsync(
            plant.Id,
            industry.CompanyName,
            plant.Name,
            _currentUser.UserId,
            cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return Map(plant);
    }

    /// <inheritdoc />
    public async Task<PlantDto> UpdateForCurrentIndustryAsync(
        Guid id,
        UpdatePlantDto dto,
        CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) throw new ArgumentException("Plant identifier is required.", nameof(id));
        ArgumentNullException.ThrowIfNull(dto);
        Validate(dto.Name, dto.PlantType, dto.Address, dto.AnnualCapacity,
            dto.EmployeeCount, dto.Latitude, dto.Longitude);
        Require(dto.Status, nameof(dto.Status));
        var status = Statuses.FirstOrDefault(x => string.Equals(x, dto.Status.Trim(),
            StringComparison.OrdinalIgnoreCase)) ?? throw new ArgumentException(
                "Status must be Active, Inactive, Maintenance, or Closed.", nameof(dto.Status));
        var industryId = await GetExistingIndustryIdAsync(cancellationToken);
        var plant = await _db.Plants.FirstOrDefaultAsync(x =>
            x.Id == id && x.IndustryId == industryId && !x.IsDeleted,
            cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Plant with ID '{id}' was not found for the current industry.");
        var location = await GetLocationAsync(dto.LocationId, cancellationToken);
        var now = _clock.UtcNow;
        await using var tx =
            await _db.Database.BeginTransactionAsync(cancellationToken);
        if (dto.IsPrimary)
        {
            await DemoteOtherPrimaries(
                industryId,
                id,
                now,
                cancellationToken);
        }

        plant.Name = dto.Name.Trim();
        plant.PlantType = dto.PlantType.Trim();
        plant.Address = dto.Address.Trim();
        plant.AnnualCapacity = dto.AnnualCapacity;
        plant.LocationId = location?.Id;
        plant.Location = location;
        plant.EmployeeCount = dto.EmployeeCount;
        plant.Latitude = dto.Latitude;
        plant.Longitude = dto.Longitude;
        plant.IsPrimary = dto.IsPrimary;
        plant.Status = status;
        plant.UpdatedAt = now;
        plant.UpdatedByUserId = _currentUser.UserId;
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return Map(plant);
    }

    private async Task<Guid> GetExistingIndustryIdAsync(
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
            throw new UnauthorizedAccessException("The request is not authenticated.");
        var id = _currentUser.IndustryId is Guid value && value != Guid.Empty ? value :
            throw new UnauthorizedAccessException(
                "The current user is not associated with an industry.");
        if (!await _db.Industries.AsNoTracking().AnyAsync(
                x => x.Id == id && !x.IsDeleted,
                cancellationToken))
            throw new KeyNotFoundException($"Industry with ID '{id}' was not found.");
        return id;
    }

    private async Task<Location?> GetLocationAsync(
        Guid? locationId,
        CancellationToken cancellationToken)
    {
        if (!locationId.HasValue)
            return null;
        if (locationId.Value == Guid.Empty)
            throw new ArgumentException("Location identifier cannot be empty.", nameof(locationId));
        return await _db.Locations.FirstOrDefaultAsync(
            x => x.Id == locationId.Value && !x.IsDeleted,
            cancellationToken)
            ?? throw new KeyNotFoundException("Location was not found.");
    }
     
    private async Task<IndustryEntity> GetActiveIndustryAsync(
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
            throw new UnauthorizedAccessException("The request is not authenticated.");
        var id = _currentUser.IndustryId is Guid value && value != Guid.Empty ? value :
            throw new UnauthorizedAccessException(
                "The current user is not associated with an industry.");
        var industry = await _db.Industries.AsNoTracking().SingleOrDefaultAsync(
            x => x.Id == id && !x.IsDeleted,
            cancellationToken)
            ?? throw new KeyNotFoundException($"Industry with ID '{id}' was not found.");
        if (!industry.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "The industry must be active before creating a facility.");
        return industry;
    }

    private async Task DemoteOtherPrimaries(
        Guid industryId,
        Guid? exclude,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var plants = await _db.Plants.Where(x => x.IndustryId == industryId && x.IsPrimary &&
            !x.IsDeleted && (!exclude.HasValue || x.Id != exclude.Value))
            .ToListAsync(cancellationToken);
        foreach (var p in plants)
        {
            p.IsPrimary = false; p.UpdatedAt = now; p.UpdatedByUserId = _currentUser.UserId;
        }
    }

    private static void Validate(string? name, string? type, string? address,
        decimal capacity, int employees, decimal? latitude, decimal? longitude)
    {
        Require(name, nameof(name)); Require(type, nameof(type)); Require(address, nameof(address));
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (employees < 0) throw new ArgumentOutOfRangeException(nameof(employees));
        if (latitude is < -90 or > 90) throw new ArgumentOutOfRangeException(nameof(latitude));
        if (longitude is < -180 or > 180) throw new ArgumentOutOfRangeException(nameof(longitude));
    }
    private static void Require(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException($"{name} is required.", name);
    }
    private static PlantDto Map(Plant x) => new()
    {
        Id = x.Id,
        IndustryId = x.IndustryId,
        Name = x.Name,
        PlantCode = x.PlantCode,
        PlantType = x.PlantType,
        Address = x.Address,
        LocationId = x.LocationId,
        State = x.Location?.State ?? "Unspecified",
        Latitude = x.Latitude,
        Longitude = x.Longitude,
        AnnualCapacity = x.AnnualCapacity,
        EmployeeCount = x.EmployeeCount,
        IsPrimary = x.IsPrimary,
        Status = x.Status,
        IsVerified = x.IsVerified,
        VerifiedAt = x.VerifiedAt
    };
}
