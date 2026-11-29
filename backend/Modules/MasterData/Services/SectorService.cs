using backend.Data;
using backend.Services.Audit;
using backend.DTOs.Admin.Sector;
using backend.Models.Masters;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Admin;

public class SectorService : ISectorService
{
    private readonly ApplicationDbContext _db;

    private readonly IAuditService _auditService;

public SectorService(
    ApplicationDbContext db,
    IAuditService auditService)
{
    _db = db;
    _auditService = auditService;
}

    public async Task<List<SectorResponse>>
        GetAllAsync()
    {
        return await _db.Sectors
            .Where(x => !x.IsDeleted)
            .Select(x =>
                new SectorResponse
                {
                    Id = x.Id,
                    Name = x.Name,
                    Description = x.Description
                })
            .ToListAsync();
    }

    public async Task<SectorResponse>
        CreateAsync(
            CreateSectorRequest request)
    {
        var sector = new Sector
        {
            Name = request.Name,
            Description = request.Description
        };

        _db.Sectors.Add(sector);

        await _db.SaveChangesAsync();
        await _auditService.LogAsync(
    "Master",
    "Create",
    "Sector",
    sector.Id,
    $"Sector {sector.Name} created");

        return new SectorResponse
        {
            Id = sector.Id,
            Name = sector.Name,
            Description = sector.Description
        };
    }

    public async Task UpdateAsync(
        Guid id,
        UpdateSectorRequest request)
    {
        var sector =
            await _db.Sectors
                .FirstOrDefaultAsync(x =>
                    x.Id == id);

        if (sector == null)
        {
            throw new Exception(
                "Sector not found");
        }

        sector.Name = request.Name;
        sector.Description =
            request.Description;

        sector.UpdatedAt =
            DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(
    "Master",
    "Update",
    "Sector",
    sector.Id,
    $"Sector {sector.Name} updated");
    }

    public async Task DeleteAsync(
        Guid id)
    {
        var sector =
            await _db.Sectors
                .FirstOrDefaultAsync(x =>
                    x.Id == id);

        if (sector == null)
        {
            throw new Exception(
                "Sector not found");
        }

        sector.IsDeleted = true;

        await _db.SaveChangesAsync();
        await _auditService.LogAsync(
    "Master",
    "Delete",
    "Sector",
    sector.Id,
    $"Sector {sector.Name} deleted");
    }
}
