using backend.Data;
using backend.DTOs.Common;
using backend.DTOs.WasteInventory;
using backend.Models.Waste;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Waste;

/// <summary>
/// Provides waste-inventory operations scoped to the
/// currently authenticated Industry.
/// </summary>
public sealed class WasteInventoryService
    : IWasteInventoryService
{
    private static readonly string[]
        AllowedClassifications =
        {
            "Non-Hazardous",
            "Hazardous",
            "Recyclable",
            "Reusable By-Product"
        };

    private static readonly string[]
        AllowedStatuses =
        {
            "Available",
            "Reserved",
            "LowStock",
            "OutOfStock",
            "Archived"
        };

    private readonly ApplicationDbContext _db;

    private readonly ICurrentUserService
        _currentUserService;

    /// <summary>
    /// Initializes the Waste Inventory service.
    /// </summary>
    public WasteInventoryService(
        ApplicationDbContext db,
        ICurrentUserService currentUserService)
    {
        _db = db
            ?? throw new ArgumentNullException(
                nameof(db));

        _currentUserService =
            currentUserService
            ?? throw new ArgumentNullException(
                nameof(currentUserService));
    }

    /// <inheritdoc />
    public async Task<
        PaginationResponseDto<WasteInventoryDto>>
        GetCurrentIndustryInventoryAsync(
            WasteInventorySearchDto request)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        ValidatePagination(request);

        var industryId =
            GetCurrentIndustryId();

        if (request.PlantId.HasValue)
        {
            await EnsurePlantBelongsToIndustryAsync(
                request.PlantId.Value,
                industryId);
        }

        var query = _db.WasteInventories
            .AsNoTracking()
            .Where(inventory =>
                inventory.Plant.IndustryId ==
                    industryId &&
                !inventory.IsDeleted &&
                !inventory.Plant.IsDeleted &&
                !inventory.WasteType.IsDeleted &&
                !inventory.Unit.IsDeleted);

        if (request.PlantId.HasValue)
        {
            query = query.Where(inventory =>
                inventory.PlantId ==
                request.PlantId.Value);
        }

        if (request.WasteTypeId.HasValue)
        {
            query = query.Where(inventory =>
                inventory.WasteTypeId ==
                request.WasteTypeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(
                request.Status))
        {
            var status = RequireAllowedValue(
                request.Status,
                AllowedStatuses,
                nameof(request.Status));

            query = query.Where(inventory =>
                inventory.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(
                request.SearchTerm))
        {
            var searchPattern =
                $"%{request.SearchTerm.Trim()}%";

            query = query.Where(inventory =>
                EF.Functions.ILike(
                    inventory.InventoryCode,
                    searchPattern) ||
                EF.Functions.ILike(
                    inventory.WasteType.Name,
                    searchPattern) ||
                EF.Functions.ILike(
                    inventory.Plant.Name,
                    searchPattern));
        }

        var totalRecords =
            await query.CountAsync();

        var items = await query
            .OrderByDescending(inventory =>
                inventory.CreatedAt)
            .ThenBy(inventory =>
                inventory.InventoryCode)
            .Skip(
                (request.PageNumber - 1) *
                request.PageSize)
            .Take(request.PageSize)
            .Select(inventory =>
                new WasteInventoryDto
                {
                    Id = inventory.Id,

                    PlantId =
                        inventory.PlantId,

                    PlantName =
                        inventory.Plant.Name,

                    WasteTypeId =
                        inventory.WasteTypeId,

                    WasteTypeName =
                        inventory.WasteType.Name,

                    WasteCategoryName =
                        inventory
                            .WasteType
                            .WasteCategory
                            .Name,

                    UnitId =
                        inventory.UnitId,

                    UnitName =
                        inventory.Unit.Name,

                    UnitSymbol =
                        inventory.Unit.Symbol,

                    Quantity =
                        inventory.Quantity,

                    ReservedQuantity =
                        inventory.ReservedQuantity,

                    AvailableQuantity =
                        inventory.AvailableQuantity,

                    PricePerUnit =
                        inventory.PricePerUnit,

                    AvailableFrom =
                        inventory.AvailableFrom,

                    Classification =
                        inventory.Classification,

                    InventoryCode =
                        inventory.InventoryCode,

                    Status =
                        inventory.Status,

                    Description =
                        inventory.Description,

                    StorageLocation =
                        inventory.StorageLocation
                })
            .ToListAsync();

        return new PaginationResponseDto<
            WasteInventoryDto>
        {
            Items = items,

            PageNumber =
                request.PageNumber,

            PageSize =
                request.PageSize,

            TotalRecords =
                totalRecords,

            TotalPages =
                totalRecords == 0
                    ? 0
                    : (int)Math.Ceiling(
                        totalRecords /
                        (double)request.PageSize)
        };
    }

    /// <inheritdoc />
    public async Task<WasteInventoryDto>
        CreateInventoryAsync(
            CreateWasteInventoryDto request)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        ValidateCreateRequest(request);

        var industryId =
            GetCurrentIndustryId();

        await EnsureActiveIndustryAsync(industryId);

        await EnsurePlantBelongsToIndustryAsync(
            request.PlantId,
            industryId);

        await EnsureWasteTypeExistsAsync(
            request.WasteTypeId);

        await EnsureUnitExistsAsync(
            request.UnitId);

        var classification =
            RequireAllowedValue(
                request.Classification,
                AllowedClassifications,
                nameof(request.Classification));

        var status =
            RequireAllowedValue(
                request.Status,
                AllowedStatuses,
                nameof(request.Status));

        /*
         * Available Quantity is calculated by the service.
         *
         * The console and API clients should not be trusted
         * to calculate this operational value correctly.
         */
        var availableQuantity =
            request.Quantity -
            request.ReservedQuantity;

        /*
         * Inventory Code is generated by the service.
         *
         * Example:
         * INV-20261125174522-A91C48F2
         */
        var inventoryCode =
            CreateInventoryCode();

        var utcNow =
            DateTime.UtcNow;

        var inventory =
            new WasteInventory
            {
                Id =
                    Guid.NewGuid(),

                PlantId =
                    request.PlantId,

                WasteTypeId =
                    request.WasteTypeId,

                UnitId =
                    request.UnitId,

                Quantity =
                    request.Quantity,

                ReservedQuantity =
                    request.ReservedQuantity,

                AvailableQuantity =
                    availableQuantity,

                PricePerUnit =
                    request.PricePerUnit,

                /*
                 * Use the date supplied by the user.
                 *
                 * The previous implementation ignored this
                 * value and always used the current date.
                 */
                AvailableFrom =
                    request.AvailableFrom,

                Classification =
                    classification,

                /*
                 * Ignore request.InventoryCode because the
                 * service owns Inventory Code generation.
                 */
                InventoryCode =
                    inventoryCode,

                Status =
                    status,

                Description =
                    NormalizeOptionalText(
                        request.Description),

                StorageLocation =
                    NormalizeOptionalText(
                        request.StorageLocation),

                CreatedAt =
                    utcNow,

                CreatedByUserId =
                    _currentUserService.UserId,

                IsDeleted =
                    false
            };

        await _db.WasteInventories.AddAsync(
            inventory);

        await _db.SaveChangesAsync();

        return await GetInventoryByIdAsync(
            inventory.Id,
            industryId);
    }

    private async Task EnsureActiveIndustryAsync(Guid industryId)
    {
        var industry = await _db.Industries
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.Id == industryId &&
                !item.IsDeleted);

        if (industry is null)
        {
            throw new KeyNotFoundException("Industry was not found.");
        }

        if (!industry.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The industry must be active before it can manage waste inventory.");
        }
    }

    /// <summary>
    /// Retrieves a newly created Inventory and maps it to its
    /// response DTO.
    /// </summary>
    private async Task<WasteInventoryDto>
        GetInventoryByIdAsync(
            Guid inventoryId,
            Guid industryId)
    {
        return await _db.WasteInventories
            .AsNoTracking()
            .Where(inventory =>
                inventory.Id == inventoryId &&
                inventory.Plant.IndustryId ==
                    industryId &&
                !inventory.IsDeleted)
            .Select(inventory =>
                new WasteInventoryDto
                {
                    Id =
                        inventory.Id,

                    PlantId =
                        inventory.PlantId,

                    PlantName =
                        inventory.Plant.Name,

                    WasteTypeId =
                        inventory.WasteTypeId,

                    WasteTypeName =
                        inventory.WasteType.Name,

                    WasteCategoryName =
                        inventory
                            .WasteType
                            .WasteCategory
                            .Name,

                    UnitId =
                        inventory.UnitId,

                    UnitName =
                        inventory.Unit.Name,

                    UnitSymbol =
                        inventory.Unit.Symbol,

                    Quantity =
                        inventory.Quantity,

                    ReservedQuantity =
                        inventory.ReservedQuantity,

                    AvailableQuantity =
                        inventory.AvailableQuantity,

                    PricePerUnit =
                        inventory.PricePerUnit,

                    AvailableFrom =
                        inventory.AvailableFrom,

                    Classification =
                        inventory.Classification,

                    InventoryCode =
                        inventory.InventoryCode,

                    Status =
                        inventory.Status,

                    Description =
                        inventory.Description,

                    StorageLocation =
                        inventory.StorageLocation
                })
            .SingleAsync();
    }

    /// <summary>
    /// Validates the data required to create Inventory.
    /// </summary>
    private static void ValidateCreateRequest(
        CreateWasteInventoryDto request)
    {
        if (request.PlantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Plant identifier is required.",
                nameof(request.PlantId));
        }

        if (request.WasteTypeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Waste Type identifier is required.",
                nameof(request.WasteTypeId));
        }

        if (request.UnitId == Guid.Empty)
        {
            throw new ArgumentException(
                "Unit identifier is required.",
                nameof(request.UnitId));
        }

        if (request.Quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.Quantity),
                "Total quantity must be greater " +
                "than zero.");
        }

        if (request.ReservedQuantity < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.ReservedQuantity),
                "Reserved quantity cannot be negative.");
        }

        if (request.ReservedQuantity >
            request.Quantity)
        {
            throw new ArgumentException(
                "Reserved quantity cannot exceed " +
                "total quantity.",
                nameof(request.ReservedQuantity));
        }

        if (request.PricePerUnit < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PricePerUnit),
                "Price per unit cannot be negative.");
        }

        /*
         * The service calculates Available Quantity.
         *
         * request.AvailableQuantity is intentionally not
         * validated or persisted.
         */

        if (string.IsNullOrWhiteSpace(
                request.Classification))
        {
            throw new ArgumentException(
                "Waste classification is required.",
                nameof(request.Classification));
        }

        if (string.IsNullOrWhiteSpace(
                request.Status))
        {
            throw new ArgumentException(
                "Inventory status is required.",
                nameof(request.Status));
        }

        if (request.Description?.Length > 2000)
        {
            throw new ArgumentException(
                "Description cannot exceed " +
                "2000 characters.",
                nameof(request.Description));
        }

        if (request.StorageLocation?.Length > 500)
        {
            throw new ArgumentException(
                "Storage location cannot exceed " +
                "500 characters.",
                nameof(request.StorageLocation));
        }
    }

    /// <summary>
    /// Verifies that the specified Plant belongs to the
    /// authenticated user's Industry.
    /// </summary>
    private async Task
        EnsurePlantBelongsToIndustryAsync(
            Guid plantId,
            Guid industryId)
    {
        if (plantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Plant identifier cannot be empty.",
                nameof(plantId));
        }

        var plantExists =
            await _db.Plants
                .AsNoTracking()
                .AnyAsync(plant =>
                    plant.Id == plantId &&
                    plant.IndustryId ==
                        industryId &&
                    !plant.IsDeleted);

        if (!plantExists)
        {
            throw new KeyNotFoundException(
                "The selected Plant was not found " +
                "for the current Industry.");
        }
    }

    /// <summary>
    /// Verifies that the selected Waste Type exists.
    /// </summary>
    private async Task EnsureWasteTypeExistsAsync(
        Guid wasteTypeId)
    {
        if (wasteTypeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Waste Type identifier cannot be empty.",
                nameof(wasteTypeId));
        }

        var wasteTypeExists =
            await _db.WasteTypes
                .AsNoTracking()
                .AnyAsync(wasteType =>
                    wasteType.Id == wasteTypeId &&
                    !wasteType.IsDeleted &&
                    !wasteType
                        .WasteCategory
                        .IsDeleted);

        if (!wasteTypeExists)
        {
            throw new KeyNotFoundException(
                "The selected Waste Type was not found.");
        }
    }

    /// <summary>
    /// Verifies that the selected Unit exists.
    /// </summary>
    private async Task EnsureUnitExistsAsync(
        Guid unitId)
    {
        if (unitId == Guid.Empty)
        {
            throw new ArgumentException(
                "Unit identifier cannot be empty.",
                nameof(unitId));
        }

        var unitExists =
            await _db.Units
                .AsNoTracking()
                .AnyAsync(unit =>
                    unit.Id == unitId &&
                    !unit.IsDeleted);

        if (!unitExists)
        {
            throw new KeyNotFoundException(
                "The selected Unit was not found.");
        }
    }

    /// <summary>
    /// Resolves the authenticated user's Industry identifier.
    /// </summary>
    private Guid GetCurrentIndustryId()
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedAccessException(
                "The current request is not authenticated.");
        }

        if (_currentUserService.IndustryId
                is not Guid industryId ||
            industryId == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "The current user is not associated " +
                "with an Industry.");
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

    /// <summary>
    /// Resolves an input value to its canonical allowed value.
    /// </summary>
    private static string RequireAllowedValue(
        string? value,
        IReadOnlyCollection<string> allowedValues,
        string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{propertyName} is required.",
                propertyName);
        }

        var canonicalValue =
            allowedValues.FirstOrDefault(
                allowedValue =>
                    allowedValue.Equals(
                        value.Trim(),
                        StringComparison.OrdinalIgnoreCase));

        if (canonicalValue is null)
        {
            throw new ArgumentException(
                $"{propertyName} must be one of: " +
                $"{string.Join(", ", allowedValues)}.",
                propertyName);
        }

        return canonicalValue;
    }

    /// <summary>
    /// Creates a collision-resistant Inventory reference code.
    /// </summary>
    private static string CreateInventoryCode()
    {
        var uniqueSuffix =
            Guid.NewGuid()
                .ToString("N")[..8]
                .ToUpperInvariant();

        return
            $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}-" +
            uniqueSuffix;
    }

    /// <summary>
    /// Converts blank optional input to null.
    /// </summary>
    private static string? NormalizeOptionalText(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}