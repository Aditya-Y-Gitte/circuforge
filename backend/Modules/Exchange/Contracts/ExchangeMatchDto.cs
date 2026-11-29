namespace backend.DTOs.Exchange;
/// <summary>Represents a persisted circular-exchange recommendation.</summary>
public class ExchangeMatchDto
{
    public Guid MatchId { get; set; }
    public Guid MarketplaceListingId { get; set; }
    public string ListingCode { get; set; } = string.Empty;
    public string ListingTitle { get; set; } = string.Empty;
    public Guid TargetIndustryId { get; set; }
    public string TargetIndustryName { get; set; } = string.Empty;
    public decimal CompatibilityScore { get; set; }
    public decimal DistanceKm { get; set; }
    public decimal EstimatedTransportCost { get; set; }
    public decimal? EstimatedCarbonReduction { get; set; }
    public string RecommendationReason { get; set; } = string.Empty;
    public string MatchConfidence { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
