using backend.Data;
using backend.Services.Audit;
using backend.DTOs.Admin.Unit;
using backend.Models.Masters;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Admin;

public class UnitService : IUnitService
{
    private readonly ApplicationDbContext _db;
private readonly IAuditService _auditService;

public UnitService(
    ApplicationDbContext db,
    IAuditService auditService)
{
    _db = db;
    _auditService = auditService;
}

    public async Task<List<UnitResponse>>
        GetAllAsync()
    {
        return await _db.Units
            .Where(x => !x.IsDeleted)
            .Select(x =>
                new UnitResponse
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    Symbol = x.Symbol
                })
            .ToListAsync();
    }

    public async Task<UnitResponse>
        CreateAsync(
            CreateUnitRequest request)
    {
        var unit = new Unit
        {
            Code = request.Code,
            Name = request.Name,
            Symbol = request.Symbol
        };

        _db.Units.Add(unit);

        await _db.SaveChangesAsync();
        await _auditService.LogAsync(
    "Master",
    "Create",
    "Unit",
    unit.Id,
    $"Unit {unit.Name} created");

        return new UnitResponse
        {
            Id = unit.Id,
            Code = unit.Code,
            Name = unit.Name,
            Symbol = unit.Symbol
        };
    }

    public async Task UpdateAsync(
        Guid id,
        UpdateUnitRequest request)
    {
        var unit =
            await _db.Units
                .FirstOrDefaultAsync(x =>
                    x.Id == id);

        if (unit == null)
        {
            throw new Exception(
                "Unit not found");
        }

        unit.Code = request.Code;
        unit.Name = request.Name;
        unit.Symbol = request.Symbol;
        unit.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(
    "Master",
    "Update",
    "Unit",
    unit.Id,
    $"Unit {unit.Name} updated");
    }

    public async Task DeleteAsync(
        Guid id)
    {
        var unit =
            await _db.Units
                .FirstOrDefaultAsync(x =>
                    x.Id == id);

        if (unit == null)
        {
            throw new Exception(
                "Unit not found");
        }

        unit.IsDeleted = true;

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(
    "Master",
    "Delete",
    "Unit",
    unit.Id,
    $"Unit {unit.Name} deleted");
    }
}
