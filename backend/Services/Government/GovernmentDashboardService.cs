using backend.Data;
using backend.DTOs.Government.Dashboard;
using backend.Enums;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Government;

public sealed class GovernmentDashboardService : IGovernmentDashboardService
{
    private readonly ApplicationDbContext _db;
    private readonly IGovernmentAccessGuard _guard;

    public GovernmentDashboardService(ApplicationDbContext db, IGovernmentAccessGuard guard)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _guard = guard ?? throw new ArgumentNullException(nameof(guard));
    }

    public async Task<GovernmentDashboardResponseDto> GetDashboardAsync()
    {
        _guard.RequireGovernmentUser();

        var industries = _db.Industries.AsNoTracking().Where(x => !x.IsDeleted);
        var completed = _db.Transactions.AsNoTracking()
            .Where(x => !x.IsDeleted && x.Status == TransactionStatus.Completed);

        var registeredIndustries = await industries.CountAsync();
        var activeIndustries = await industries.CountAsync(x => x.Status == "Active");
        var completedCount = await completed.CountAsync();
        var completedQuantity = await completed.SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var carbonReduction = await completed
            .Select(x => x.ExchangeAgreement.ExchangeProposal.ExchangeMatch.EstimatedCarbonReduction)
            .SumAsync(x => (decimal?)x) ?? 0m;
        var openIssues = await _db.CorrectiveActions.AsNoTracking()
            .CountAsync(x => !x.IsDeleted && x.Status != "Closed");

        var approvedSubmissions = await _db.ComplianceSubmissions.AsNoTracking()
            .CountAsync(x => !x.IsDeleted && x.Status == "Approved");
        var reviewedSubmissions = await _db.ComplianceSubmissions.AsNoTracking()
            .CountAsync(x => !x.IsDeleted && x.Status != "Draft" && x.Status != "Submitted");
        var compliance = reviewedSubmissions == 0 ? 0m
            : Math.Round(approvedSubmissions * 100m / reviewedSubmissions, 2);

        var response = new GovernmentDashboardResponseDto
        {
            Metrics = new DashboardMetricsDto
            {
                RegisteredIndustries = registeredIndustries,
                RegisteredPlants = await _db.Plants.AsNoTracking().CountAsync(x => !x.IsDeleted),
                WasteExchangeVolume = completedQuantity,
                CompliancePercentage = compliance,
                CircularityScore = registeredIndustries == 0 ? 0m
                    : Math.Round(activeIndustries * 100m / registeredIndustries, 2),
                WasteRecovered = completedQuantity,
                CarbonReduction = carbonReduction,
                CompletedTransactions = completedCount,
                PendingComplianceIssues = openIssues
            }
        };

        response.MaterialFlows = await completed
            .OrderByDescending(x => x.CompletedDate)
            .Take(10)
            .Select(x => new MaterialFlowDto
            {
                MaterialName = x.ExchangeAgreement.ExchangeProposal.ExchangeMatch
                    .MarketplaceListing.WasteInventory.WasteType.Name,
                SourceState = "Unspecified",
                DestinationState = "Unspecified",
                Quantity = x.Quantity,
                ProgressPercentage = 100m
            }).ToListAsync();

        response.ComplianceAlerts = await _db.CorrectiveActions.AsNoTracking()
            .Where(x => !x.IsDeleted && x.Status != "Closed")
            .OrderByDescending(x => x.CreatedAt)
            .Take(10)
            .Select(x => new ComplianceAlertDto
            {
                Id = x.Id,
                Title = x.Title,
                IndustryName = x.ComplianceReview.ComplianceSubmission.Industry.CompanyName,
                State = "Unspecified",
                Priority = x.Severity,
                Detail = x.Description
            }).ToListAsync();

        response.RecentActivities = await _db.AuditLogs.AsNoTracking()
            .OrderByDescending(x => x.EventTimestamp)
            .Take(10)
            .Select(x => new GovernmentActivityDto
            {
                Title = x.Action + " " + x.EntityName,
                Description = x.Description,
                ActivityDate = x.EventTimestamp,
                ActivityType = x.Module
            }).ToListAsync();

        // State analytics require a Plant/Industry -> Location relationship.
        response.StateCircularity = new();
        return response;
    }
}
