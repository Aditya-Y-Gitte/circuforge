namespace backend.DTOs.Exchange;
/// <summary>Defines filters for stored exchange-match recommendations.</summary>
public class ExchangeRecommendationSearchDto
{
    public Guid ListingId { get; set; }
    public decimal? MinimumScore { get; set; }
    public int Limit { get; set; } = 20;
}
