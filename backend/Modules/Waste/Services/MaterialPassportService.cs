using backend.Data;
using backend.DTOs.MaterialPassports;
using backend.Models.Waste;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Waste;

/// <summary>Provides material-passport operations scoped to the current industry.</summary>
public sealed class MaterialPassportService : IMaterialPassportService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public MaterialPassportService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<MaterialPassportDto?> GetForInventoryAsync(Guid inventoryId)
    {
        var industryId = CurrentIndustryId();
        await EnsureOwnedInventoryAsync(inventoryId, industryId);

        return await _db.MaterialPassports.AsNoTracking()
            .Where(passport =>
                passport.WasteInventoryId == inventoryId &&
                !passport.IsDeleted)
            .Select(passport => new MaterialPassportDto
            {
                Id = passport.Id,
                SourceProcess = passport.SourceProcess,
                Composition = passport.Composition,
                PurityPercentage = passport.PurityPercentage,
                MoisturePercentage = passport.MoisturePercentage,
                CarbonFootprint = passport.CarbonFootprint,
                EnvironmentalImpact = passport.EnvironmentalImpact,
                RecommendedUseCases = passport.RecommendedUseCases,
                HandlingInstructions = passport.HandlingInstructions,
                StorageRequirements = passport.StorageRequirements,
                Remarks = passport.Remarks
            })
            .FirstOrDefaultAsync();
    }

    public async Task<MaterialPassportDto> CreateForInventoryAsync(
        Guid inventoryId,
        CreateMaterialPassportDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        Validate(inventoryId, request.SourceProcess, request.Composition,
            request.PurityPercentage, request.MoisturePercentage,
            request.CarbonFootprint);
        var industryId = CurrentIndustryId();
        await EnsureOwnedInventoryAsync(inventoryId, industryId);

        if (await _db.MaterialPassports.AnyAsync(passport =>
            passport.WasteInventoryId == inventoryId && !passport.IsDeleted))
        {
            throw new InvalidOperationException(
                "A material passport already exists for this inventory.");
        }

        var now = _clock.UtcNow;
        var passport = new MaterialPassport
        {
            Id = Guid.NewGuid(),
            WasteInventoryId = inventoryId,
            CreatedAt = now,
            CreatedByUserId = _currentUser.UserId,
            IsDeleted = false
        };
        Apply(passport, request.SourceProcess, request.Composition,
            request.PurityPercentage, request.MoisturePercentage,
            request.CarbonFootprint, request.EnvironmentalImpact,
            request.RecommendedUseCases, request.HandlingInstructions,
            request.StorageRequirements, request.Remarks);

        await _db.MaterialPassports.AddAsync(passport);
        await _db.SaveChangesAsync();
        return Map(passport);
    }

    public async Task<MaterialPassportDto> UpdateForInventoryAsync(
        Guid inventoryId,
        UpdateMaterialPassportDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        Validate(inventoryId, request.SourceProcess, request.Composition,
            request.PurityPercentage, request.MoisturePercentage,
            request.CarbonFootprint);
        var industryId = CurrentIndustryId();
        await EnsureOwnedInventoryAsync(inventoryId, industryId);

        var passport = await _db.MaterialPassports.FirstOrDefaultAsync(x =>
            x.WasteInventoryId == inventoryId && !x.IsDeleted)
            ?? throw new KeyNotFoundException(
                "Material passport was not found for this inventory.");

        Apply(passport, request.SourceProcess, request.Composition,
            request.PurityPercentage, request.MoisturePercentage,
            request.CarbonFootprint, request.EnvironmentalImpact,
            request.RecommendedUseCases, request.HandlingInstructions,
            request.StorageRequirements, request.Remarks);
        passport.UpdatedAt = _clock.UtcNow;
        passport.UpdatedByUserId = _currentUser.UserId;
        await _db.SaveChangesAsync();
        return Map(passport);
    }

    private async Task EnsureOwnedInventoryAsync(Guid inventoryId, Guid industryId)
    {
        if (inventoryId == Guid.Empty)
            throw new ArgumentException(
                "Waste inventory identifier is required.",
                nameof(inventoryId));
        var exists = await _db.WasteInventories.AsNoTracking().AnyAsync(x =>
            x.Id == inventoryId &&
            x.Plant.IndustryId == industryId &&
            !x.IsDeleted &&
            !x.Plant.IsDeleted);
        if (!exists)
            throw new KeyNotFoundException(
                "Waste inventory was not found for the current industry.");
    }

    private Guid CurrentIndustryId() =>
        _currentUser.IsAuthenticated &&
        _currentUser.IndustryId is Guid id &&
        id != Guid.Empty
            ? id
            : throw new UnauthorizedAccessException(
                "Current user is not associated with an industry.");

    private static void Validate(
        Guid inventoryId,
        string? sourceProcess,
        string? composition,
        decimal purity,
        decimal moisture,
        decimal? carbonFootprint)
    {
        if (inventoryId == Guid.Empty)
            throw new ArgumentException(
                "Waste inventory identifier is required.",
                nameof(inventoryId));
        Require(sourceProcess, nameof(sourceProcess));
        Require(composition, nameof(composition));
        if (purity is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(purity));
        if (moisture is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(moisture));
        if (carbonFootprint is < 0)
            throw new ArgumentOutOfRangeException(nameof(carbonFootprint));
    }

    private static void Require(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} is required.", name);
    }

    private static void Apply(
        MaterialPassport passport,
        string sourceProcess,
        string composition,
        decimal purity,
        decimal moisture,
        decimal? carbonFootprint,
        string? environmentalImpact,
        string? recommendedUseCases,
        string? handlingInstructions,
        string? storageRequirements,
        string? remarks)
    {
        passport.SourceProcess = sourceProcess.Trim();
        passport.Composition = composition.Trim();
        passport.PurityPercentage = purity;
        passport.MoisturePercentage = moisture;
        passport.CarbonFootprint = carbonFootprint;
        passport.EnvironmentalImpact = Optional(environmentalImpact);
        passport.RecommendedUseCases = Optional(recommendedUseCases);
        passport.HandlingInstructions = Optional(handlingInstructions);
        passport.StorageRequirements = Optional(storageRequirements);
        passport.Remarks = Optional(remarks);
    }

    private static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static MaterialPassportDto Map(MaterialPassport passport) => new()
    {
        Id = passport.Id,
        SourceProcess = passport.SourceProcess,
        Composition = passport.Composition,
        PurityPercentage = passport.PurityPercentage,
        MoisturePercentage = passport.MoisturePercentage,
        CarbonFootprint = passport.CarbonFootprint,
        EnvironmentalImpact = passport.EnvironmentalImpact,
        RecommendedUseCases = passport.RecommendedUseCases,
        HandlingInstructions = passport.HandlingInstructions,
        StorageRequirements = passport.StorageRequirements,
        Remarks = passport.Remarks
    };
}
