using backend.Data;
using backend.Services.Audit;
using backend.DTOs.Admin.WasteCategory;
using backend.Models.Masters;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Admin;

public class WasteCategoryService
    : IWasteCategoryService
{
    private readonly ApplicationDbContext _db;

    private readonly IAuditService _auditService;

public WasteCategoryService(
    ApplicationDbContext db,
    IAuditService auditService)
{
    _db = db;
    _auditService = auditService;
}

    public async Task<List<WasteCategoryResponse>>
        GetAllAsync()
    {
        return await _db.WasteCategories
            .Where(x => !x.IsDeleted)
            .Select(x =>
                new WasteCategoryResponse
                {
                    Id = x.Id,
                    Name = x.Name,
                    Description = x.Description
                })
            .ToListAsync();
    }

    public async Task<WasteCategoryResponse>
        CreateAsync(
            CreateWasteCategoryRequest request)
    {
        var category = new WasteCategory
        {
            Name = request.Name,
            Description = request.Description
        };

        _db.WasteCategories.Add(category);

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(
    "Master",
    "Create",
    "WasteCategory",
    category.Id,
    $"Waste Category {category.Name} created");

        return new WasteCategoryResponse
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        };
    }

    public async Task UpdateAsync(
        Guid id,
        UpdateWasteCategoryRequest request)
    {
        var category =
            await _db.WasteCategories
                .FirstOrDefaultAsync(x =>
                    x.Id == id);

        if (category == null)
        {
            throw new Exception(
                "Waste Category not found");
        }

        category.Name = request.Name;
        category.Description =
            request.Description;

        category.UpdatedAt =
            DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(
    "Master",
    "Update",
    "WasteCategory",
    category.Id,
    $"Waste Category {category.Name} updated");
    }

    public async Task DeleteAsync(Guid id)
    {
        var category =
            await _db.WasteCategories
                .FirstOrDefaultAsync(x =>
                    x.Id == id);

        if (category == null)
        {
            throw new Exception(
                "Waste Category not found");
        }

        category.IsDeleted = true;

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(
    "Master",
    "Delete",
    "WasteCategory",
    category.Id,
    $"Waste Category {category.Name} deleted");
    }
}
