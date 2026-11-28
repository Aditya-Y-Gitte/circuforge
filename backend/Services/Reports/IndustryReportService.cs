using backend.Data;
using backend.DTOs.Analytics;
using backend.DTOs.Reports;
using backend.Services.Analytics;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Reports;

/// <summary>Generates live JSON reports without altering or persisting GeneratedReport.</summary>
public class IndustryReportService : IIndustryReportService
{
    private readonly ApplicationDbContext _db;
    private readonly IIndustryAnalyticsService _analytics;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public IndustryReportService(ApplicationDbContext db, IIndustryAnalyticsService analytics,
        ICurrentUserService currentUser, IDateTimeProvider clock)
    {
        _db = db; _analytics = analytics; _currentUser = currentUser; _clock = clock;
    }

    public async Task<IndustryReportDto> GenerateAsync(GenerateIndustryReportDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!string.Equals(request.Format, "Json", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Only Json report format is supported without file storage.");
        var types = new[] { "Waste", "Transactions", "Sustainability", "Combined" };
        var type = types.FirstOrDefault(x => x.Equals(request.ReportType, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException("ReportType must be Waste, Transactions, Sustainability, or Combined.");
        var industryId = _currentUser.IsAuthenticated && _currentUser.IndustryId is Guid id && id != Guid.Empty
            ? id : throw new UnauthorizedAccessException("Current user is not associated with an industry.");
        var name = await _db.Industries.AsNoTracking().Where(x => x.Id == industryId && !x.IsDeleted)
            .Select(x => x.CompanyName).SingleOrDefaultAsync()
            ?? throw new KeyNotFoundException("Industry was not found.");
        var period = new AnalyticsPeriodDto
        {
            PeriodStart = request.PeriodStart,
            PeriodEnd = request.PeriodEnd,
            GroupBy = request.GroupBy
        };
        var report = new IndustryReportDto
        {
            ReportId = Guid.NewGuid(), ReportName = $"{name} {type} Report",
            ReportType = type, Format = "Json", IndustryId = industryId,
            IndustryName = name, GeneratedAt = _clock.UtcNow, Period = period
        };
        if (type is "Combined") report.Dashboard = await _analytics.GetDashboardAsync(period);
        if (type is "Waste" or "Combined") report.Waste = await _analytics.GetWasteAnalyticsAsync(period);
        if (type is "Transactions" or "Combined") report.Transactions = await _analytics.GetTransactionAnalyticsAsync(period);
        if (type is "Sustainability" or "Combined") report.Sustainability = await _analytics.GetSustainabilityAnalyticsAsync(period);
        return report;
    }
}
