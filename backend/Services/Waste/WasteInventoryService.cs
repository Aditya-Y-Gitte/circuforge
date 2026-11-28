using backend.Data;
using backend.DTOs.Common;
using backend.DTOs.WasteInventory;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Waste;

/// <summary>
/// Provides waste-inventory queries scoped to the
/// currently authenticated industry.
/// </summary>
public class WasteInventoryService : IWasteInventoryService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUserService;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="WasteInventoryService"/> class.
    /// </summary>
    /// <param name="db">
    /// Database context used to access waste inventory data.
    /// </param>
    /// <param name="currentUserService">
    /// Service used to resolve the authenticated user's industry.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a required dependency is null.
    /// </exception>
    public WasteInventoryService(
        ApplicationDbContext db,
        ICurrentUserService currentUserService)
    {
        _db = db
            ?? throw new ArgumentNullException(
                nameof(db));

        _currentUserService = currentUserService
            ?? throw new ArgumentNullException(
                nameof(currentUserService));
    }

    /// <inheritdoc />
    public async Task<PaginationResponseDto<WasteInventoryDto>>
        GetCurrentIndustryInventoryAsync(
            WasteInventorySearchDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatePagination(request);

        var industryId = GetCurrentIndustryId();

        if (request.PlantId.HasValue)
        {
            await EnsurePlantBelongsToIndustryAsync(
                request.PlantId.Value,
                industryId);
        }

        var query = _db.WasteInventories
            .AsNoTracking()
            .Where(x =>
                x.Plant.IndustryId == industryId &&
                x.Plant.IsVerified &&
                !x.IsDeleted &&
                !x.Plant.IsDeleted);

        if (request.PlantId.HasValue)
        {
            query = query.Where(x =>
                x.PlantId == request.PlantId.Value);
        }

        if (request.WasteTypeId.HasValue)
        {
            query = query.Where(x =>
                x.WasteTypeId == request.WasteTypeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var normalizedStatus = request.Status.Trim();

            query = query.Where(x =>
                EF.Functions.ILike(
                    x.Status,
                    normalizedStatus));
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var searchPattern =
                $"%{request.SearchTerm.Trim()}%";

            query = query.Where(x =>
                EF.Functions.ILike(
                    x.InventoryCode,
                    searchPattern) ||
                EF.Functions.ILike(
                    x.WasteType.Name,
                    searchPattern) ||
                EF.Functions.ILike(
                    x.Plant.Name,
                    searchPattern));
        }

        var totalRecords = await query.CountAsync();

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.InventoryCode)
            .Skip(
                (request.PageNumber - 1) *
                request.PageSize)
            .Take(request.PageSize)
            .Select(x => new WasteInventoryDto
            {
                Id = x.Id,
                PlantId = x.PlantId,
                PlantName = x.Plant.Name,
                WasteTypeId = x.WasteTypeId,
                WasteTypeName = x.WasteType.Name,
                WasteCategoryName =
                    x.WasteType.WasteCategory.Name,
                UnitId = x.UnitId,
                UnitName = x.Unit.Name,
                UnitSymbol = x.Unit.Symbol,
                Quantity = x.Quantity,
                ReservedQuantity = x.ReservedQuantity,
                AvailableQuantity = x.AvailableQuantity,
                PricePerUnit = x.PricePerUnit,
                AvailableFrom = x.AvailableFrom,
                Classification = x.Classification,
                InventoryCode = x.InventoryCode,
                Status = x.Status,
                Description = x.Description,
                StorageLocation = x.StorageLocation
            })
            .ToListAsync();

        return new PaginationResponseDto<WasteInventoryDto>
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

    /// <summary>
    /// Verifies that the specified plant belongs to the
    /// authenticated user's industry.
    /// </summary>
    private async Task EnsurePlantBelongsToIndustryAsync(
        Guid plantId,
        Guid industryId)
    {
        if (plantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Plant identifier cannot be empty.",
                nameof(plantId));
        }

        var plantExists = await _db.Plants
            .AsNoTracking()
            .AnyAsync(x =>
                x.Id == plantId &&
                x.IndustryId == industryId &&
                x.IsVerified &&
                !x.IsDeleted);

        if (!plantExists)
        {
            throw new KeyNotFoundException(
                "Plant was not found for the current industry.");
        }
    }

    /// <summary>
    /// Resolves the authenticated user's industry identifier.
    /// </summary>
    private Guid GetCurrentIndustryId()
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedAccessException(
                "The current request is not authenticated.");
        }

        if (_currentUserService.IndustryId is not Guid industryId ||
            industryId == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "The current user is not associated with an industry.");
        }

        return industryId;
    }

    /// <summary>
    /// Validates pagination values.
    /// </summary>
    private static void ValidatePagination(
        WasteInventorySearchDto request)
    {
        if (request.PageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageNumber),
                "Page number must be at least 1.");
        }

        if (request.PageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageSize),
                "Page size must be between 1 and 100.");
        }
    }
}
