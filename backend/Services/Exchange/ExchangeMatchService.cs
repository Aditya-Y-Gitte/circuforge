using backend.Data;
using backend.DTOs.Exchange;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Exchange;

/// <summary>
/// Returns persisted exchange recommendations and
/// evidence-based compatibility results.
/// </summary>
public class ExchangeMatchService : IExchangeMatchService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUserService;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="ExchangeMatchService"/> class.
    /// </summary>
    /// <param name="db">
    /// Database context used to access exchange and marketplace data.
    /// </param>
    /// <param name="currentUserService">
    /// Service used to resolve the authenticated user's industry.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a required dependency is null.
    /// </exception>
    public ExchangeMatchService(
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
    public async Task<List<ExchangeMatchDto>>
        GetRecommendationsAsync(
            ExchangeRecommendationSearchDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateRecommendationRequest(request);

        var industryId = GetCurrentIndustryId();

        await EnsureActiveIndustryAsync(industryId);

        var listingBelongsToIndustry =
            await _db.MarketplaceListings
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == request.ListingId &&
                    x.WasteInventory.Plant.IndustryId == industryId &&
                    x.WasteInventory.Plant.IsVerified &&
                    !x.IsDeleted &&
                    !x.WasteInventory.IsDeleted &&
                    !x.WasteInventory.Plant.IsDeleted);

        if (!listingBelongsToIndustry)
        {
            throw new KeyNotFoundException(
                "Listing was not found for the current industry.");
        }

        var query = _db.ExchangeMatches
            .AsNoTracking()
            .Where(x =>
                x.MarketplaceListingId == request.ListingId &&
                x.MarketplaceListing.WasteInventory.Plant.IsVerified &&
                x.MarketplaceListing.WasteInventory.Plant.Industry.Status == "Active" &&
                x.TargetIndustry.Plants.Any(plant =>
                plant.IsVerified && !plant.IsDeleted &&
                x.TargetIndustry.Status == "Active") &&
                !x.IsDeleted &&
                x.Status != "Rejected" &&
                x.Status != "Expired" &&
                x.CompatibilityScore >= 0 &&
                x.CompatibilityScore <= 100);

        if (request.MinimumScore.HasValue)
        {
            query = query.Where(x =>
                x.CompatibilityScore >=
                request.MinimumScore.Value);
        }

        var resultLimit = Math.Clamp(
            request.Limit,
            1,
            100);

        return await query
            .OrderByDescending(x => x.CompatibilityScore)
            .ThenBy(x => x.DistanceKm)
            .ThenBy(x => x.EstimatedTransportCost)
            .Take(resultLimit)
            .Select(x => new ExchangeMatchDto
            {
                MatchId = x.Id,
                MarketplaceListingId = x.MarketplaceListingId,
                ListingCode = x.MarketplaceListing.ListingCode,
                ListingTitle = x.MarketplaceListing.Title,
                TargetIndustryId = x.TargetIndustryId,
                TargetIndustryName = x.TargetIndustry.CompanyName,
                CompatibilityScore = x.CompatibilityScore,
                DistanceKm = x.DistanceKm,
                EstimatedTransportCost =
                    x.EstimatedTransportCost,
                EstimatedCarbonReduction =
                    x.EstimatedCarbonReduction,
                RecommendationReason =
                    x.RecommendationReason,
                MatchConfidence = x.MatchConfidence,
                Status = x.Status
            })
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<CompatibilityResultDto>
        AnalyzeCompatibilityAsync(
            CompatibilityRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateCompatibilityRequest(request);

        await EnsureActiveIndustryAsync(GetCurrentIndustryId());

        await EnsureWasteTypeExistsAsync(
            request.SourceWasteTypeId);

        await EnsureSectorExistsAsync(
            request.TargetIndustrySectorId);

        var evidence = await _db.ExchangeMatches
            .AsNoTracking()
            .Where(x =>
                !x.IsDeleted &&
                x.MarketplaceListing.WasteInventory.Plant.IsVerified &&
                x.MarketplaceListing.WasteInventory.Plant.Industry.Status == "Active" &&
                x.TargetIndustry.Plants.Any(plant =>
                    plant.IsVerified && !plant.IsDeleted &&
                    x.TargetIndustry.Status == "Active") &&
                x.MarketplaceListing
                    .WasteInventory
                    .WasteTypeId == request.SourceWasteTypeId &&
                x.TargetIndustry.SectorId ==
                    request.TargetIndustrySectorId &&
                x.CompatibilityScore >= 0 &&
                x.CompatibilityScore <= 100 &&
                x.Status != "Rejected" &&
                x.Status != "Expired")
            .OrderByDescending(x => x.CompatibilityScore)
            .ThenBy(x => x.DistanceKm)
            .ThenBy(x => x.EstimatedTransportCost)
            .Select(x => new
            {
                MatchId = x.Id,
                x.CompatibilityScore,
                x.RecommendationReason,
                x.MatchConfidence,
                x.DistanceKm,
                x.EstimatedTransportCost
            })
            .FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException(
                "No persisted compatibility evidence exists for " +
                "this waste type and target sector.");

        return new CompatibilityResultDto
        {
            CompatibilityScore = evidence.CompatibilityScore,
            Recommendation = evidence.RecommendationReason,
            EvidenceMatchId = evidence.MatchId,
            EvidenceBasis =
                "Highest-scoring active persisted ExchangeMatch " +
                "for the selected waste type and target sector.",
            Conditions = new List<string>
            {
                $"Confidence: {evidence.MatchConfidence}",
                $"Distance: {evidence.DistanceKm} km",
                "Estimated transport cost: " +
                $"{evidence.EstimatedTransportCost}"
            }
        };
    }

    /// <summary>
    /// Verifies that the source waste type exists.
    /// </summary>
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
                "The industry must be active before it can return exchange matches.");
        }
    }

    private async Task EnsureWasteTypeExistsAsync(
        Guid wasteTypeId)
    {
        var wasteTypeExists = await _db.WasteTypes
            .AsNoTracking()
            .AnyAsync(x =>
                x.Id == wasteTypeId &&
                !x.IsDeleted);

        if (!wasteTypeExists)
        {
            throw new KeyNotFoundException(
                "Source waste type was not found.");
        }
    }

    /// <summary>
    /// Verifies that the target industry sector exists.
    /// </summary>
    private async Task EnsureSectorExistsAsync(
        Guid sectorId)
    {
        var sectorExists = await _db.Sectors
            .AsNoTracking()
            .AnyAsync(x =>
                x.Id == sectorId &&
                !x.IsDeleted);

        if (!sectorExists)
        {
            throw new KeyNotFoundException(
                "Target sector was not found.");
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
    /// Validates match-recommendation search values.
    /// </summary>
    private static void ValidateRecommendationRequest(
        ExchangeRecommendationSearchDto request)
    {
        if (request.ListingId == Guid.Empty)
        {
            throw new ArgumentException(
                "Listing identifier is required.",
                nameof(request.ListingId));
        }

        if (request.MinimumScore is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.MinimumScore),
                "Minimum score must be between 0 and 100.");
        }

        if (request.Limit < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.Limit),
                "Limit must be at least 1.");
        }
    }

    /// <summary>
    /// Validates compatibility-analysis request identifiers.
    /// </summary>
    private static void ValidateCompatibilityRequest(
        CompatibilityRequestDto request)
    {
        if (request.SourceWasteTypeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Source waste type identifier is required.",
                nameof(request.SourceWasteTypeId));
        }

        if (request.TargetIndustrySectorId == Guid.Empty)
        {
            throw new ArgumentException(
                "Target industry sector identifier is required.",
                nameof(request.TargetIndustrySectorId));
        }
    }
}
