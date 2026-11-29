using backend.DTOs.Exchange;
namespace backend.Services.Exchange;
/// <summary>Defines stored recommendation and evidence-based compatibility operations.</summary>
public interface IExchangeMatchService
{
    Task<List<ExchangeMatchDto>> GetRecommendationsAsync(ExchangeRecommendationSearchDto request);
    Task<CompatibilityResultDto> AnalyzeCompatibilityAsync(CompatibilityRequestDto request);
}
