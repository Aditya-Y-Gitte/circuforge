using backend.DTOs.Government.Dashboard;

namespace backend.Services.Government;

/// <summary>
/// Provides Government dashboard metrics and analytics.
/// </summary>
public interface IGovernmentDashboardService
{
    /// <summary>
    /// Retrieves Government dashboard information.
    /// </summary>
    Task<GovernmentDashboardResponseDto> GetDashboardAsync();
}
