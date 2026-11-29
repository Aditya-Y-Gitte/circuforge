using backend.Data;
using backend.DTOs.WasteInventory;
using backend.Models.Industries;
using backend.Models.Masters;
using backend.Models.Waste;
using backend.Services.Infrastructure;
using backend.Services.Waste;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class WasteInventoryServiceTests
{
    [Fact]
    public async Task CreateInventoryDerivesAvailabilityStatusAndCode()
    {
        var industryId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var sector = new Sector { Id = Guid.NewGuid(), Name = "Manufacturing" };
        var industry = new Industry
        {
            Id = industryId,
            SectorId = sector.Id,
            Sector = sector,
            CompanyName = "Example Manufacturing",
            Status = "Active"
        };
        var plant = new Plant
        {
            Id = Guid.NewGuid(),
            IndustryId = industryId,
            Industry = industry,
            Name = "Main Plant"
        };
        var category = new WasteCategory
        {
            Id = Guid.NewGuid(),
            Name = "Paper"
        };
        var wasteType = new WasteType
        {
            Id = Guid.NewGuid(),
            WasteCategoryId = category.Id,
            WasteCategory = category,
            Name = "Recovered Paper"
        };
        var unit = new Unit
        {
            Id = Guid.NewGuid(),
            Code = "KG",
            Name = "Kilogram",
            Symbol = "kg"
        };

        await using var db = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .ConfigureWarnings(warnings => warnings.Ignore(
                    InMemoryEventId.TransactionIgnoredWarning))
                .Options);
        db.AddRange(sector, industry, plant, category, wasteType, unit);
        await db.SaveChangesAsync();

        var service = new WasteInventoryService(
            db,
            new TestCurrentUser(userId, industryId));
        var result = await service.CreateInventoryAsync(new CreateWasteInventoryDto
        {
            PlantId = plant.Id,
            WasteTypeId = wasteType.Id,
            UnitId = unit.Id,
            Quantity = 125,
            PricePerUnit = 4,
            AvailableFrom = new DateOnly(2026, 12, 1),
            Classification = "Recyclable"
        });

        var stored = await db.WasteInventories.SingleAsync();
        Assert.Equal(125, stored.AvailableQuantity);
        Assert.Equal(0, stored.ReservedQuantity);
        Assert.Equal(WasteInventoryStatuses.Available, stored.Status);
        Assert.StartsWith("INV-", stored.InventoryCode);
        Assert.Equal(stored.InventoryCode, result.InventoryCode);
    }

    private sealed class TestCurrentUser(Guid userId, Guid industryId)
        : ICurrentUserService
    {
        public bool IsAuthenticated => true;
        public Guid UserId => userId;
        public string Email => "admin@example.test";
        public string Role => "ORGANIZATION_ADMIN";
        public Guid? IndustryId => industryId;
    }
}
