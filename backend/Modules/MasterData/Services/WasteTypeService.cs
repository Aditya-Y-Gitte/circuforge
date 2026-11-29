using backend.Data;
using backend.DTOs.Common;
using backend.DTOs.Masters.WasteTypes;
using backend.Models.Masters;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Masters;

/// <summary>
/// Provides operations for managing waste types.
/// </summary>
public class WasteTypeService : IWasteTypeService
{
    private readonly ApplicationDbContext _context;

    public WasteTypeService(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<WasteTypeDto>> GetAllAsync()
    {
        return await _context.WasteTypes
            .Where(x => !x.IsDeleted)
            .Select(x => new WasteTypeDto
            {
                Id = x.Id,
                WasteCategoryId = x.WasteCategoryId,
                Name = x.Name,
                Description = x.Description
            })
            .ToListAsync();
    }

    public async Task<WasteTypeDto?> GetByIdAsync(
        Guid id)
    {
        return await _context.WasteTypes
            .Where(x =>
                x.Id == id &&
                !x.IsDeleted)
            .Select(x => new WasteTypeDto
            {
                Id = x.Id,
                WasteCategoryId = x.WasteCategoryId,
                Name = x.Name,
                Description = x.Description
            })
            .FirstOrDefaultAsync();
    }

    public async Task<PaginationResponseDto<WasteTypeDto>>
        GetPagedAsync(
            PaginationRequestDto request)
    {
        var query = _context.WasteTypes
            .Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(
            request.SearchTerm))
        {
            query = query.Where(x =>
                x.Name.Contains(
                    request.SearchTerm));
        }

        var totalRecords =
            await query.CountAsync();

        var items = await query
            .Skip((request.PageNumber - 1)
                * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new WasteTypeDto
            {
                Id = x.Id,
                WasteCategoryId = x.WasteCategoryId,
                Name = x.Name,
                Description = x.Description
            })
            .ToListAsync();

        return new PaginationResponseDto<WasteTypeDto>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(
                totalRecords /
                (double)request.PageSize)
        };
    }

    public async Task<WasteTypeDto> CreateAsync(
        CreateWasteTypeDto dto)
    {
        var categoryExists =
            await _context.WasteCategories
                .AnyAsync(x =>
                    x.Id == dto.WasteCategoryId &&
                    !x.IsDeleted);

        if (!categoryExists)
        {
            throw new Exception(
                "Waste category not found.");
        }

        var wasteType = new WasteType
        {
            Id = Guid.NewGuid(),
            WasteCategoryId =
                dto.WasteCategoryId,
            Name = dto.Name,
            Description = dto.Description,
            CreatedAt = DateTime.UtcNow
        };

        _context.WasteTypes.Add(
            wasteType);

        await _context.SaveChangesAsync();

        return new WasteTypeDto
        {
            Id = wasteType.Id,
            WasteCategoryId =
                wasteType.WasteCategoryId,
            Name = wasteType.Name,
            Description = wasteType.Description
        };
    }

    public async Task<WasteTypeDto> UpdateAsync(
        Guid id,
        UpdateWasteTypeDto dto)
    {
        var wasteType =
            await _context.WasteTypes
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    !x.IsDeleted);

        if (wasteType == null)
        {
            throw new Exception(
                "Waste type not found.");
        }

        wasteType.WasteCategoryId =
            dto.WasteCategoryId;
        wasteType.Name = dto.Name;
        wasteType.Description =
            dto.Description;
        wasteType.UpdatedAt =
            DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new WasteTypeDto
        {
            Id = wasteType.Id,
            WasteCategoryId =
                wasteType.WasteCategoryId,
            Name = wasteType.Name,
            Description = wasteType.Description
        };
    }

    public async Task<bool> DeleteAsync(
        Guid id)
    {
        var wasteType =
            await _context.WasteTypes
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    !x.IsDeleted);

        if (wasteType == null)
        {
            throw new Exception(
                "Waste type not found.");
        }

        wasteType.IsDeleted = true;
        wasteType.UpdatedAt =
            DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return true;
    }
}
