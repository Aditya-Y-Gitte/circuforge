using backend.Data;
using backend.DTOs.Common;
using backend.DTOs.ESGProfiles;
using backend.Models.Industries;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Industry;

/// <summary>
/// Provides operations for creating, retrieving,
/// updating, and soft deleting industry ESG profiles.
/// </summary>
public class ESGProfileService : IESGProfileService
{
    private readonly ApplicationDbContext _context;

    /// <summary>
    /// Initializes a new ESG profile service.
    /// </summary>
    /// <param name="context">
    /// Database context used to access Circuforge data.
    /// </param>
    public ESGProfileService(
        ApplicationDbContext context)
    {
        _context = context
            ?? throw new ArgumentNullException(
                nameof(context));
    }

    /// <inheritdoc />
    public async Task<List<ESGProfileDto>>
        GetAllAsync()
    {
        return await _context.ESGProfiles
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderByDescending(x => x.ReportingYear)
            .Select(x => MapToDtoExpression(x))
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<ESGProfileDto?> GetByIdAsync(
        Guid id)
    {
        ValidateIdentifier(
            id,
            "ESG profile");

        return await _context.ESGProfiles
            .AsNoTracking()
            .Where(x =>
                x.Id == id &&
                !x.IsDeleted)
            .Select(x => MapToDtoExpression(x))
            .FirstOrDefaultAsync();
    }

    /// <inheritdoc />
    public async Task<
        PaginationResponseDto<ESGProfileDto>>
        GetPagedAsync(
            PaginationRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatePagination(request);

        var query = _context.ESGProfiles
            .AsNoTracking()
            .Where(x => !x.IsDeleted);

        var searchTerm =
            request.SearchTerm?.Trim();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var searchPattern =
                $"%{searchTerm}%";

            if (int.TryParse(
                searchTerm,
                out var reportingYear))
            {
                query = query.Where(x =>
                    x.ReportingYear == reportingYear ||
                    EF.Functions.ILike(
                        x.Industry.CompanyName,
                        searchPattern));
            }
            else
            {
                query = query.Where(x =>
                    EF.Functions.ILike(
                        x.Industry.CompanyName,
                        searchPattern));
            }
        }

        var totalRecords =
            await query.CountAsync();

        query = ApplySorting(
            query,
            request.SortBy,
            request.SortDescending);

        var items = await query
            .Skip(
                (request.PageNumber - 1) *
                request.PageSize)
            .Take(request.PageSize)
            .Select(x => MapToDtoExpression(x))
            .ToListAsync();

        return new PaginationResponseDto<ESGProfileDto>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords,
            TotalPages = totalRecords == 0
                ? 0
                : (int)Math.Ceiling(
                    totalRecords /
                    (double)request.PageSize)
        };
    }

    /// <inheritdoc />
    public async Task<List<ESGProfileDto>>
        GetByIndustryIdAsync(
            Guid industryId)
    {
        ValidateIdentifier(
            industryId,
            "Industry");

        var industryExists =
            await _context.Industries
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == industryId &&
                    !x.IsDeleted);

        if (!industryExists)
        {
            throw new KeyNotFoundException(
                $"Industry with ID '{industryId}' was not found.");
        }

        return await _context.ESGProfiles
            .AsNoTracking()
            .Where(x =>
                x.IndustryId == industryId &&
                !x.IsDeleted)
            .OrderByDescending(x => x.ReportingYear)
            .Select(x => MapToDtoExpression(x))
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<ESGProfileDto> CreateAsync(
        CreateESGProfileDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        ValidateCreateDto(dto);

        var industryExists =
            await _context.Industries
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == dto.IndustryId &&
                    !x.IsDeleted);

        if (!industryExists)
        {
            throw new InvalidOperationException(
                "The selected industry does not exist or is inactive.");
        }

        var profileExists =
            await _context.ESGProfiles
                .AsNoTracking()
                .AnyAsync(x =>
                    x.IndustryId == dto.IndustryId &&
                    x.ReportingYear == dto.ReportingYear &&
                    !x.IsDeleted);

        if (profileExists)
        {
            throw new InvalidOperationException(
                "An active ESG profile already exists for " +
                "this industry and reporting year.");
        }

        var profile = new ESGProfile
        {
            Id = Guid.NewGuid(),
            IndustryId = dto.IndustryId,
            ReportingYear = dto.ReportingYear,
            NetZeroTargetYear = dto.NetZeroTargetYear,
            WasteRecoveryTarget = dto.WasteRecoveryTarget,
            WasteRecoveryActual = dto.WasteRecoveryActual,
            CarbonReductionTarget =
                dto.CarbonReductionTarget,
            CarbonReductionActual =
                dto.CarbonReductionActual,
            RenewableEnergyTarget =
                dto.RenewableEnergyTarget,
            RenewableEnergyActual =
                dto.RenewableEnergyActual,
            WaterRecyclingTarget =
                dto.WaterRecyclingTarget,
            WaterRecyclingActual =
                dto.WaterRecyclingActual,
            Remarks = NormalizeOptional(dto.Remarks),
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        try
        {
            await _context.ESGProfiles.AddAsync(profile);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            throw new InvalidOperationException(
                "The ESG profile could not be created. " +
                "Verify that the industry and ESG values are valid.",
                exception);
        }

        return MapToDto(profile);
    }

    /// <inheritdoc />
    public async Task<ESGProfileDto> UpdateAsync(
        Guid id,
        UpdateESGProfileDto dto)
    {
        ValidateIdentifier(
            id,
            "ESG profile");

        ArgumentNullException.ThrowIfNull(dto);

        ValidateUpdateDto(dto);

        var profile =
            await _context.ESGProfiles
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    !x.IsDeleted);

        if (profile is null)
        {
            throw new KeyNotFoundException(
                $"ESG profile with ID '{id}' was not found.");
        }

        var duplicateProfile =
            await _context.ESGProfiles
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id != id &&
                    x.IndustryId ==
                    profile.IndustryId &&
                    x.ReportingYear ==
                    dto.ReportingYear &&
                    !x.IsDeleted);

        if (duplicateProfile)
        {
            throw new InvalidOperationException(
                "Another active ESG profile already exists " +
                "for this industry and reporting year.");
        }

        profile.ReportingYear =
            dto.ReportingYear;
        profile.NetZeroTargetYear =
            dto.NetZeroTargetYear;
        profile.WasteRecoveryTarget =
            dto.WasteRecoveryTarget;
        profile.WasteRecoveryActual =
            dto.WasteRecoveryActual;
        profile.CarbonReductionTarget =
            dto.CarbonReductionTarget;
        profile.CarbonReductionActual =
            dto.CarbonReductionActual;
        profile.RenewableEnergyTarget =
            dto.RenewableEnergyTarget;
        profile.RenewableEnergyActual =
            dto.RenewableEnergyActual;
        profile.WaterRecyclingTarget =
            dto.WaterRecyclingTarget;
        profile.WaterRecyclingActual =
            dto.WaterRecyclingActual;
        profile.Remarks =
            NormalizeOptional(dto.Remarks);
        profile.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new InvalidOperationException(
                "The ESG profile was modified by another " +
                "operation. Reload the record and try again.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw new InvalidOperationException(
                "The ESG profile could not be updated.",
                exception);
        }

        return MapToDto(profile);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(
        Guid id)
    {
        ValidateIdentifier(
            id,
            "ESG profile");

        var profile =
            await _context.ESGProfiles
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    !x.IsDeleted);

        if (profile is null)
        {
            throw new KeyNotFoundException(
                $"ESG profile with ID '{id}' was not found.");
        }

        profile.IsDeleted = true;
        profile.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync();

            return true;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new InvalidOperationException(
                "The ESG profile was modified by another " +
                "operation. Reload the record and try again.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw new InvalidOperationException(
                "The ESG profile could not be deleted.",
                exception);
        }
    }

    private static IQueryable<ESGProfile> ApplySorting(
        IQueryable<ESGProfile> query,
        string? sortBy,
        bool descending)
    {
        var normalizedSortBy =
            sortBy?.Trim().ToLowerInvariant();

        return normalizedSortBy switch
        {
            null or "" => query.OrderByDescending(
                x => x.ReportingYear),

            "reportingyear" => descending
                ? query.OrderByDescending(x => x.ReportingYear)
                : query.OrderBy(x => x.ReportingYear),

            "industryname" => descending
                ? query.OrderByDescending(
                    x => x.Industry.CompanyName)
                : query.OrderBy(
                    x => x.Industry.CompanyName),

            "wasterecoveryactual" => descending
                ? query.OrderByDescending(
                    x => x.WasteRecoveryActual)
                : query.OrderBy(
                    x => x.WasteRecoveryActual),

            "carbonreductionactual" => descending
                ? query.OrderByDescending(
                    x => x.CarbonReductionActual)
                : query.OrderBy(
                    x => x.CarbonReductionActual),

            "renewableenergyactual" => descending
                ? query.OrderByDescending(
                    x => x.RenewableEnergyActual)
                : query.OrderBy(
                    x => x.RenewableEnergyActual),

            "waterrecyclingactual" => descending
                ? query.OrderByDescending(
                    x => x.WaterRecyclingActual)
                : query.OrderBy(
                    x => x.WaterRecyclingActual),

            "createdat" => descending
                ? query.OrderByDescending(x => x.CreatedAt)
                : query.OrderBy(x => x.CreatedAt),

            _ => throw new ArgumentException(
                $"Unsupported ESG profile sort property '{sortBy}'.",
                nameof(sortBy))
        };
    }

    private static void ValidateCreateDto(
        CreateESGProfileDto dto)
    {
        ValidateIdentifier(
            dto.IndustryId,
            "Industry");

        ValidateEsgValues(
            dto.ReportingYear,
            dto.NetZeroTargetYear,
            dto.WasteRecoveryTarget,
            dto.WasteRecoveryActual,
            dto.CarbonReductionTarget,
            dto.CarbonReductionActual,
            dto.RenewableEnergyTarget,
            dto.RenewableEnergyActual,
            dto.WaterRecyclingTarget,
            dto.WaterRecyclingActual);
    }

    private static void ValidateUpdateDto(
        UpdateESGProfileDto dto)
    {
        ValidateEsgValues(
            dto.ReportingYear,
            dto.NetZeroTargetYear,
            dto.WasteRecoveryTarget,
            dto.WasteRecoveryActual,
            dto.CarbonReductionTarget,
            dto.CarbonReductionActual,
            dto.RenewableEnergyTarget,
            dto.RenewableEnergyActual,
            dto.WaterRecyclingTarget,
            dto.WaterRecyclingActual);
    }

    private static void ValidateEsgValues(
        int reportingYear,
        int? netZeroTargetYear,
        decimal wasteRecoveryTarget,
        decimal wasteRecoveryActual,
        decimal carbonReductionTarget,
        decimal carbonReductionActual,
        decimal renewableEnergyTarget,
        decimal renewableEnergyActual,
        decimal waterRecyclingTarget,
        decimal waterRecyclingActual)
    {
        var currentYear = DateTime.UtcNow.Year;

        if (reportingYear < 2000 ||
            reportingYear > currentYear + 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reportingYear),
                $"Reporting year must be between 2000 and " +
                $"{currentYear + 1}.");
        }

        if (netZeroTargetYear.HasValue &&
            netZeroTargetYear.Value < reportingYear)
        {
            throw new ArgumentOutOfRangeException(
                nameof(netZeroTargetYear),
                "Net-zero target year cannot be earlier " +
                "than the reporting year.");
        }

        ValidatePercentage(
            wasteRecoveryTarget,
            nameof(wasteRecoveryTarget));

        ValidatePercentage(
            wasteRecoveryActual,
            nameof(wasteRecoveryActual));

        ValidatePercentage(
            carbonReductionTarget,
            nameof(carbonReductionTarget));

        ValidatePercentage(
            carbonReductionActual,
            nameof(carbonReductionActual));

        ValidatePercentage(
            renewableEnergyTarget,
            nameof(renewableEnergyTarget));

        ValidatePercentage(
            renewableEnergyActual,
            nameof(renewableEnergyActual));

        ValidatePercentage(
            waterRecyclingTarget,
            nameof(waterRecyclingTarget));

        ValidatePercentage(
            waterRecyclingActual,
            nameof(waterRecyclingActual));
    }

    private static void ValidatePercentage(
        decimal value,
        string propertyName)
    {
        if (value < 0 || value > 100)
        {
            throw new ArgumentOutOfRangeException(
                propertyName,
                $"{propertyName} must be between 0 and 100.");
        }
    }

    private static void ValidatePagination(
        PaginationRequestDto request)
    {
        if (request.PageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageNumber),
                "Page number must be at least 1.");
        }

        if (request.PageSize < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageSize),
                "Page size must be at least 1.");
        }
    }

    private static void ValidateIdentifier(
        Guid id,
        string entityName)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                $"{entityName} identifier cannot be empty.",
                nameof(id));
        }
    }

    private static string? NormalizeOptional(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static ESGProfileDto MapToDtoExpression(
        ESGProfile profile)
    {
        return new ESGProfileDto
        {
            Id = profile.Id,
            IndustryId = profile.IndustryId,
            ReportingYear = profile.ReportingYear,
            NetZeroTargetYear = profile.NetZeroTargetYear,
            WasteRecoveryTarget =
                profile.WasteRecoveryTarget,
            WasteRecoveryActual =
                profile.WasteRecoveryActual,
            CarbonReductionTarget =
                profile.CarbonReductionTarget,
            CarbonReductionActual =
                profile.CarbonReductionActual,
            RenewableEnergyTarget =
                profile.RenewableEnergyTarget,
            RenewableEnergyActual =
                profile.RenewableEnergyActual,
            WaterRecyclingTarget =
                profile.WaterRecyclingTarget,
            WaterRecyclingActual =
                profile.WaterRecyclingActual,
            Remarks = profile.Remarks
        };
    }

    private static ESGProfileDto MapToDto(
        ESGProfile profile)
    {
        return MapToDtoExpression(profile);
    }
}
