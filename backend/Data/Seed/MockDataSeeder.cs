using System.Linq.Expressions;
using backend.Models.Common;
using backend.Models.Industries;
using backend.Models.Masters;
using backend.Models.Marketplace;
using backend.Models.Waste;
using Microsoft.EntityFrameworkCore;

namespace backend.Data.Seed;

public static partial class MockDataSeeder
{
    private static readonly IndustrySeed[] IndustrySeeds =
    {
        new()
        {
            CompanyName = "Sahyadri Sugar and Bioenergy Ltd",
            RegistrationCode = "SUG",
            SectorName = "Sugar",
            SectorDescription = "Sugar manufacturing and bioenergy.",
            FoundedYear = 1998,
            EmployeeCount = 720,
            City = "Kolhapur",
            District = "Kolhapur",
            PlantName = "Sahyadri Sugar Works",
            AnnualCapacity = 600000,
            ContactName = "Aarav Patil",
            ContactEmail = "aarav.patil@sugar.example.invalid",
            WasteItems =
            {
                new(
                    "Bagasse",
                    "Organic Waste",
                    "Fibrous sugarcane residue used as a renewable process by-product.",
                    "Reusable By-Product",
                    4200,
                    850),
                new(
                    "Press Mud",
                    "Organic Waste",
                    "Filter cake from sugar clarification, available for soil amendment.",
                    "Reusable By-Product",
                    680,
                    1200)
            }
        },
        new()
        {
            CompanyName = "Western Paper Mills Ltd",
            RegistrationCode = "PAP",
            SectorName = "Paper",
            SectorDescription = "Paper, paperboard, and recycled-fibre manufacturing.",
            FoundedYear = 2004,
            EmployeeCount = 460,
            City = "Pune",
            District = "Pune",
            PlantName = "Western Paper Mill",
            AnnualCapacity = 180000,
            ContactName = "Meera Kulkarni",
            ContactEmail = "meera.kulkarni@paper.example.invalid",
            WasteItems =
            {
                new(
                    "Paper Sludge",
                    "Paper Waste",
                    "Dewatered fibre and filler residue from paper production.",
                    "Recyclable",
                    950,
                    700),
                new(
                    "Paper Trim",
                    "Paper Waste",
                    "Clean edge trim from paper converting operations.",
                    "Recyclable",
                    310,
                    2400)
            }
        },
        new()
        {
            CompanyName = "Vidarbha Steel Works Ltd",
            RegistrationCode = "STL",
            SectorName = "Steel",
            SectorDescription = "Primary steelmaking and downstream steel processing.",
            FoundedYear = 1995,
            EmployeeCount = 1850,
            City = "Nagpur",
            District = "Nagpur",
            PlantName = "Vidarbha Integrated Steel Plant",
            AnnualCapacity = 1250000,
            ContactName = "Rohan Deshmukh",
            ContactEmail = "rohan.deshmukh@steel.example.invalid",
            WasteItems =
            {
                new(
                    "Blast Furnace Slag",
                    "Mineral Waste",
                    "Granulated ironmaking slag suitable for cement and aggregate applications.",
                    "Reusable By-Product",
                    5600,
                    1350),
                new(
                    "Mill Scale",
                    "Metal Waste",
                    "Iron-rich oxide scale recovered from hot rolling operations.",
                    "Recyclable",
                    740,
                    6200)
            }
        },
        new()
        {
            CompanyName = "Deccan Cement Industries Ltd",
            RegistrationCode = "CEM",
            SectorName = "Cement",
            SectorDescription = "Cement, clinker, and construction-material manufacturing.",
            FoundedYear = 2001,
            EmployeeCount = 930,
            City = "Chandrapur",
            District = "Chandrapur",
            PlantName = "Deccan Cement Works",
            AnnualCapacity = 900000,
            ContactName = "Ananya Shinde",
            ContactEmail = "ananya.shinde@cement.example.invalid",
            WasteItems =
            {
                new(
                    "Cement Kiln Dust",
                    "Mineral Waste",
                    "Collected kiln dust available for compatible cementitious applications.",
                    "Reusable By-Product",
                    1250,
                    950),
                new(
                    "Concrete Debris",
                    "Construction Waste",
                    "Sorted rejected concrete and demolition aggregate.",
                    "Recyclable",
                    2100,
                    500)
            }
        }
    };

    public static async Task<IReadOnlyList<SeededAccountCredential>> SeedAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var seedData = new SeedData();

        var unit = await GetOrCreateAsync(
            dbContext.Units,
            unit => unit.Code == "T",
            () => new Unit(),
            unit =>
            {
                unit.Code = "T";
                unit.Name = "Metric tonnes";
                unit.Symbol = "t";
                unit.IsActive = true;
            },
            now,
            cancellationToken);

        foreach (var industrySeed in IndustrySeeds)
        {
            var sector = await GetOrCreateAsync(
                dbContext.Sectors,
                existing => existing.Name == industrySeed.SectorName,
                () => new Sector(),
                existing =>
                {
                    existing.Name = industrySeed.SectorName;
                    existing.Description = industrySeed.SectorDescription;
                },
                now,
                cancellationToken);
            seedData.Sectors[industrySeed.RegistrationCode] = sector;

            var industry = await GetOrCreateAsync(
                dbContext.Industries,
                existing => existing.RegistrationId ==
                    $"DEMO-CF-{industrySeed.RegistrationCode}-001",
                () => new Industry(),
                existing =>
                {
                    existing.CompanyName = industrySeed.CompanyName;
                    existing.RegistrationId =
                        $"DEMO-CF-{industrySeed.RegistrationCode}-001";
                    existing.GSTIN =
                        $"DEMO-GST-{industrySeed.RegistrationCode}-01";
                    existing.CIN =
                        $"DEMO-CIN-{industrySeed.RegistrationCode}-001";
                    existing.Email =
                        $"info@{industrySeed.SectorName.ToLowerInvariant()}.example.invalid";
                    existing.Phone = "+91-200-555-0100";
                    existing.Website = "https://example.invalid";
                    existing.RegisteredAddress =
                        $"{industrySeed.City}, Maharashtra, India";
                    existing.FoundedYear = industrySeed.FoundedYear;
                    existing.EmployeeCount = industrySeed.EmployeeCount;
                    existing.Status = "Active";
                    existing.SectorId = sector.Id;
                },
                now,
                cancellationToken);
            seedData.Industries[industrySeed.RegistrationCode] = industry;

            var location = await GetOrCreateAsync(
                dbContext.Locations,
                existing =>
                    existing.Country == "India" &&
                    existing.State == "Maharashtra" &&
                    existing.City == industrySeed.City,
                () => new Location(),
                existing =>
                {
                    existing.Country = "India";
                    existing.State = "Maharashtra";
                    existing.City = industrySeed.City;
                    existing.District = industrySeed.District;
                    existing.PostalCode = "000000";
                },
                now,
                cancellationToken);

            var plant = await GetOrCreateAsync(
                dbContext.Plants,
                existing => existing.PlantCode ==
                    $"DEMO-{industrySeed.RegistrationCode}-PLT-01",
                () => new Plant(),
                existing =>
                {
                    existing.IndustryId = industry.Id;
                    existing.LocationId = location.Id;
                    existing.Name = industrySeed.PlantName;
                    existing.PlantCode =
                        $"DEMO-{industrySeed.RegistrationCode}-PLT-01";
                    existing.PlantType = "Manufacturing Plant";
                    existing.Address =
                        $"{industrySeed.City}, Maharashtra, India";
                    existing.AnnualCapacity = industrySeed.AnnualCapacity;
                    existing.EmployeeCount = industrySeed.EmployeeCount / 2;
                    existing.IsPrimary = true;
                    existing.Status = PlantStatuses.Active;
                    existing.IsVerified = true;
                    existing.VerifiedAt = now;
                    existing.VerificationNotes =
                        "Pre-verified sample facility.";
                },
                now,
                cancellationToken);
            await GetOrCreateAsync(
                dbContext.ContactPersons,
                existing =>
                    existing.IndustryId == industry.Id &&
                    existing.Email == industrySeed.ContactEmail,
                () => new ContactPerson(),
                existing =>
                {
                    existing.IndustryId = industry.Id;
                    existing.FullName = industrySeed.ContactName;
                    existing.Designation = "Sustainability Manager";
                    existing.Email = industrySeed.ContactEmail;
                    existing.Phone = "+91-200-555-0101";
                    existing.IsPrimary = true;
                },
                now,
                cancellationToken);

            await GetOrCreateAsync(
                dbContext.ESGProfiles,
                existing =>
                    existing.IndustryId == industry.Id &&
                    existing.ReportingYear == now.Year,
                () => new ESGProfile(),
                existing =>
                {
                    existing.IndustryId = industry.Id;
                    existing.ReportingYear = now.Year;
                    existing.NetZeroTargetYear = 2045;
                    existing.WasteRecoveryTarget = 85;
                    existing.WasteRecoveryActual = 62;
                    existing.CarbonReductionTarget = 40;
                    existing.CarbonReductionActual = 18;
                    existing.RenewableEnergyTarget = 50;
                    existing.RenewableEnergyActual = 27;
                    existing.WaterRecyclingTarget = 75;
                    existing.WaterRecyclingActual = 54;
                    existing.Remarks = "Illustrative sample ESG metrics.";
                },
                now,
                cancellationToken);

            foreach (var wasteSeed in industrySeed.WasteItems)
            {
                if (!seedData.WasteCategories.TryGetValue(
                        wasteSeed.CategoryName,
                        out var category))
                {
                    category = await GetOrCreateAsync(
                        dbContext.WasteCategories,
                        existing => existing.Name == wasteSeed.CategoryName,
                        () => new WasteCategory(),
                        existing =>
                        {
                            existing.Name = wasteSeed.CategoryName;
                            existing.Description =
                                $"Sample category for {wasteSeed.CategoryName.ToLowerInvariant()} materials.";
                        },
                        now,
                        cancellationToken);
                    seedData.WasteCategories[wasteSeed.CategoryName] = category;
                    var matchingCategoryIds = await dbContext.WasteCategories
                        .Where(existing =>
                            existing.Name == wasteSeed.CategoryName)
                        .Select(existing => existing.Id)
                        .ToListAsync(cancellationToken);
                    if (!matchingCategoryIds.Contains(category.Id))
                    {
                        matchingCategoryIds.Add(category.Id);
                    }

                    seedData.WasteCategoryIds[wasteSeed.CategoryName] =
                        matchingCategoryIds;
                }

                var wasteType = await GetOrCreateAsync(
                    dbContext.WasteTypes,
                    existing =>
                        existing.Name == wasteSeed.Name &&
                        seedData.WasteCategoryIds[wasteSeed.CategoryName]
                            .Contains(existing.WasteCategoryId),
                    () => new WasteType(),
                    existing =>
                    {
                        existing.Name = wasteSeed.Name;
                        existing.Description = wasteSeed.Description;
                        existing.WasteCategoryId = category.Id;
                    },
                    now,
                    cancellationToken);

                var inventoryCode =
                    $"DEMO-{industrySeed.RegistrationCode}-{ToCode(wasteSeed.Name)}";
                var inventory = await GetOrCreateAsync(
                    dbContext.WasteInventories,
                    existing => existing.InventoryCode == inventoryCode,
                    () => new WasteInventory(),
                    existing =>
                    {
                        existing.PlantId = plant.Id;
                        existing.WasteTypeId = wasteType.Id;
                        existing.UnitId = unit.Id;
                        existing.Quantity = wasteSeed.Quantity;
                        existing.ReservedQuantity = 0;
                        existing.AvailableQuantity = wasteSeed.Quantity;
                        existing.PricePerUnit = wasteSeed.PricePerTonne;
                        existing.AvailableFrom = today;
                        existing.Classification = wasteSeed.Classification;
                        existing.InventoryCode = inventoryCode;
                        existing.Status = WasteInventoryStatuses.Available;
                        existing.Description = wasteSeed.Description;
                        existing.StorageLocation =
                            $"{industrySeed.City} materials yard";
                    },
                    now,
                    cancellationToken);

                var listingCode =
                    $"DEMO-{industrySeed.RegistrationCode}-LST-{ToCode(wasteSeed.Name)}";
                var listing = await GetOrCreateAsync(
                    dbContext.MarketplaceListings,
                    existing => existing.ListingCode == listingCode,
                    () => new MarketplaceListing(),
                    existing =>
                    {
                        existing.WasteInventoryId = inventory.Id;
                        existing.ListingCode = listingCode;
                        existing.Title = $"{wasteSeed.Name} - {industrySeed.CompanyName}";
                        existing.Description = wasteSeed.Description;
                        existing.AvailableQuantity = wasteSeed.Quantity;
                        existing.ReservedQuantity = 0;
                        existing.PricePerUnit = wasteSeed.PricePerTonne;
                        existing.MinimumOrderQuantity =
                            Math.Min(10, wasteSeed.Quantity);
                        existing.PublishDate = today;
                        existing.ExpiryDate = today.AddDays(90);
                        existing.Status = MarketplaceListingStatuses.Published;
                        existing.IsPublished = true;
                        existing.TotalViews = 25;
                        existing.TotalInquiries = 2;
                    },
                    now,
                    cancellationToken);
                var seedKey = GetSeedKey(
                    industrySeed.RegistrationCode,
                    wasteSeed.Name);
                seedData.Inventories[seedKey] = inventory;
                seedData.Listings[seedKey] = listing;
            }
        }

        var identity = await SeedDemoIdentityAsync(
            dbContext,
            seedData,
            now,
            cancellationToken);
        await SeedDemoBusinessDataAsync(
            dbContext,
            seedData,
            identity,
            now,
            today,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        return identity.Credentials;
    }

    private static string GetSeedKey(string industryCode, string materialName) =>
        $"{industryCode}:{ToCode(materialName)}";

    private static async Task<TEntity> GetOrCreateAsync<TEntity>(
        DbSet<TEntity> set,
        Expression<Func<TEntity, bool>> predicate,
        Func<TEntity> create,
        Action<TEntity> update,
        DateTime now,
        CancellationToken cancellationToken)
        where TEntity : BaseEntity
    {
        var entity = await set.FirstOrDefaultAsync(predicate, cancellationToken);
        if (entity is null)
        {
            entity = create();
            entity.CreatedAt = now;
            set.Add(entity);
        }
        else
        {
            entity.UpdatedAt = now;
        }

        entity.IsDeleted = false;
        update(entity);
        return entity;
    }

    private static string ToCode(string value) =>
        string.Concat(value
            .Where(char.IsLetterOrDigit)
            .Select(char.ToUpperInvariant));

    private sealed class IndustrySeed
    {
        public string CompanyName { get; init; } = string.Empty;
        public string RegistrationCode { get; init; } = string.Empty;
        public string SectorName { get; init; } = string.Empty;
        public string SectorDescription { get; init; } = string.Empty;
        public int FoundedYear { get; init; }
        public int EmployeeCount { get; init; }
        public string City { get; init; } = string.Empty;
        public string District { get; init; } = string.Empty;
        public string PlantName { get; init; } = string.Empty;
        public decimal AnnualCapacity { get; init; }
        public string ContactName { get; init; } = string.Empty;
        public string ContactEmail { get; init; } = string.Empty;
        public List<WasteSeed> WasteItems { get; } = new();
    }

    private sealed record WasteSeed(
        string Name,
        string CategoryName,
        string Description,
        string Classification,
        decimal Quantity,
        decimal PricePerTonne);
}
