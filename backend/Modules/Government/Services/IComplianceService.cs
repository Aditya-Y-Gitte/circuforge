using backend.DTOs.Government.Compliance;

namespace backend.Services.Government;

/// <summary>
/// Provides Government compliance analytics,
/// submission-review, and notice operations.
/// </summary>
public interface IComplianceService
{
    /// <summary>
    /// Retrieves Government compliance analytics.
    /// </summary>
    Task<ComplianceAnalyticsResponseDto> GetComplianceDashboardAsync();

    /// <summary>
    /// Reviews a specific compliance submission.
    /// </summary>
    Task SaveReviewAsync(
        ComplianceReviewRequestDto request);

    /// <summary>
    /// Issues a compliance notice to an Industry.
    /// </summary>
    Task SendNoticeAsync(
        SendComplianceNoticeRequestDto request);
}
