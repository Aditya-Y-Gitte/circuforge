using backend.DTOs.Analytics;

namespace backend.Services.Analytics;

public interface IIndustryAnalyticsService
{
    Task<IndustryDashboardAnalyticsDto> GetDashboardAsync(AnalyticsPeriodDto period);
    Task<IndustryWasteAnalyticsDto> GetWasteAnalyticsAsync(AnalyticsPeriodDto period);
    Task<IndustryTransactionAnalyticsDto> GetTransactionAnalyticsAsync(AnalyticsPeriodDto period);
    Task<IndustrySustainabilityAnalyticsDto> GetSustainabilityAnalyticsAsync(AnalyticsPeriodDto period);
}
