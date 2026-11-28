using backend.Data;
using backend.DTOs.Analytics;
using backend.Enums;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Analytics;

/// <summary>Calculates live Industry analytics from existing operational tables.</summary>
public class IndustryAnalyticsService : IIndustryAnalyticsService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public IndustryAnalyticsService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Converts a DateOnly analytics period into UTC timestamp
    /// boundaries suitable for PostgreSQL timestamp with time zone
    /// comparisons.
    ///
    /// The start boundary is inclusive. The end boundary is exclusive,
    /// one day after the requested PeriodEnd.
    /// </summary>
    private static (
        DateTime StartUtc,
        DateTime EndExclusiveUtc)
        GetUtcPeriodBounds(
            AnalyticsPeriodDto period)
    {
        ArgumentNullException.ThrowIfNull(period);

        if (period.PeriodStart == default)
        {
            throw new ArgumentException(
                "Period start is required.",
                nameof(period));
        }

        if (period.PeriodEnd == default)
        {
            throw new ArgumentException(
                "Period end is required.",
                nameof(period));
        }

        if (period.PeriodEnd <
            period.PeriodStart)
        {
            throw new ArgumentException(
                "Period end cannot be earlier " +
                "than period start.",
                nameof(period));
        }

        var startUtc =
            DateTime.SpecifyKind(
                period.PeriodStart.ToDateTime(
                    TimeOnly.MinValue),
                DateTimeKind.Utc);

        var endExclusiveUtc =
            DateTime.SpecifyKind(
                period.PeriodEnd
                    .AddDays(1)
                    .ToDateTime(
                        TimeOnly.MinValue),
                DateTimeKind.Utc);

        return (
            startUtc,
            endExclusiveUtc);
    }

    public async Task<IndustryDashboardAnalyticsDto> GetDashboardAsync(
        AnalyticsPeriodDto period)
    {
        ValidatePeriod(period);
        var industryId = IndustryId();
        var start = period.PeriodStart.ToDateTime(TimeOnly.MinValue);
        var end = period.PeriodEnd.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var today = DateOnly.FromDateTime(_clock.UtcNow);

        return new IndustryDashboardAnalyticsDto
        {
            Period = period,
            ActivePlants = await _db.Plants.AsNoTracking().CountAsync(x =>
                x.IndustryId == industryId && !x.IsDeleted && x.Status == "Active"),
            ActiveInventoryItems = await _db.WasteInventories.AsNoTracking().CountAsync(x =>
                x.Plant.IndustryId == industryId && !x.IsDeleted),
            TotalWasteQuantity = await SumWaste(industryId, x => x.Quantity),
            AvailableWasteQuantity = await SumWaste(industryId, x => x.AvailableQuantity),
            PublishedListings = await _db.MarketplaceListings.AsNoTracking().CountAsync(x =>
                x.WasteInventory.Plant.IndustryId == industryId && !x.IsDeleted &&
                x.IsPublished && x.Status == "Published"),
            ActiveTransactions = await _db.Transactions.AsNoTracking().CountAsync(x =>
                !x.IsDeleted && (x.SellerIndustryId == industryId || x.BuyerIndustryId == industryId) &&
                x.Status != TransactionStatus.Completed && x.Status != TransactionStatus.Cancelled),
            CompletedTransactions = await _db.Transactions.AsNoTracking().CountAsync(x =>
                !x.IsDeleted && (x.SellerIndustryId == industryId || x.BuyerIndustryId == industryId) &&
                x.Status == TransactionStatus.Completed && x.CreatedAt >= start && x.CreatedAt < end),
            CompletedTransactionValue = await _db.Transactions.AsNoTracking()
                .Where(x => !x.IsDeleted && (x.SellerIndustryId == industryId || x.BuyerIndustryId == industryId) &&
                    x.Status == TransactionStatus.Completed && x.CreatedAt >= start && x.CreatedAt < end)
                .SumAsync(x => (decimal?)x.TotalAmount) ?? 0,
            PaidAmount = await _db.Payments.AsNoTracking()
                .Where(x => !x.IsDeleted && x.Status == PaymentStatus.Paid &&
                    (x.Transaction.SellerIndustryId == industryId || x.Transaction.BuyerIndustryId == industryId) &&
                    x.PaymentDate >= start && x.PaymentDate < end)
                .SumAsync(x => (decimal?)x.Amount) ?? 0,
            UnreadNotifications = _currentUser.UserId is Guid userId
                ? await _db.Notifications.AsNoTracking().CountAsync(x =>
                    x.UserId == userId && !x.IsDeleted && !x.IsRead && !x.IsExpired)
                : 0,
            ExpiringCertificates = await _db.ComplianceCertificates.AsNoTracking().CountAsync(x =>
                x.IndustryId == industryId && !x.IsDeleted && x.ExpiryDate >= today &&
                x.ExpiryDate <= today.AddDays(x.RenewalReminderDays)),
            OpenCorrectiveActions = await _db.CorrectiveActions.AsNoTracking().CountAsync(x =>
                x.ComplianceReview.ComplianceSubmission.IndustryId == industryId &&
                !x.IsDeleted && x.Status != "Closed")
        };
    }

    public async Task<IndustryWasteAnalyticsDto> GetWasteAnalyticsAsync(
        AnalyticsPeriodDto period)
    {
        ValidatePeriod(period);
        var industryId = IndustryId();
        var start = period.PeriodStart.ToDateTime(TimeOnly.MinValue);
        var end = period.PeriodEnd.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var query = _db.WasteInventories.AsNoTracking().Where(x =>
            x.Plant.IndustryId == industryId && !x.IsDeleted &&
            x.CreatedAt >= start && x.CreatedAt < end);
        return new IndustryWasteAnalyticsDto
        {
            Period = period,
            TotalQuantity = await query.SumAsync(x => (decimal?)x.Quantity) ?? 0,
            ReservedQuantity = await query.SumAsync(x => (decimal?)x.ReservedQuantity) ?? 0,
            AvailableQuantity = await query.SumAsync(x => (decimal?)x.AvailableQuantity) ?? 0,
            ByPlant = await query.GroupBy(x => x.Plant.Name)
                .Select(x => new NamedMetricDto { Name = x.Key, Value = x.Sum(y => y.Quantity) }).ToListAsync(),
            ByWasteType = await query.GroupBy(x => x.WasteType.Name)
                .Select(x => new NamedMetricDto { Name = x.Key, Value = x.Sum(y => y.Quantity) }).ToListAsync(),
            ByCategory = await query.GroupBy(x => x.WasteType.WasteCategory.Name)
                .Select(x => new NamedMetricDto { Name = x.Key, Value = x.Sum(y => y.Quantity) }).ToListAsync(),
            ByStatus = await query.GroupBy(x => x.Status)
                .Select(x => new NamedMetricDto { Name = x.Key, Value = x.Sum(y => y.Quantity) }).ToListAsync(),
            Trend = (await query.Select(x => new { x.CreatedAt, x.Quantity }).ToListAsync())
                .GroupBy(x => PeriodKey(x.CreatedAt, period.GroupBy))
                .OrderBy(x => x.Key)
                .Select(x => new TimeSeriesMetricDto { Period = x.Key, Value = x.Sum(y => y.Quantity) }).ToList()
        };
    }

    public async Task<IndustryTransactionAnalyticsDto> GetTransactionAnalyticsAsync(
        AnalyticsPeriodDto period)
    {
        ValidatePeriod(period);
        var industryId = IndustryId();
        var start = period.PeriodStart.ToDateTime(TimeOnly.MinValue);
        var end = period.PeriodEnd.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var query = _db.Transactions.AsNoTracking().Where(x =>
            !x.IsDeleted && (x.SellerIndustryId == industryId || x.BuyerIndustryId == industryId) &&
            x.CreatedAt >= start && x.CreatedAt < end);
        var transactions = await query.Select(x => new
        {
            x.CreatedAt,
            x.TotalAmount,
            x.Status,
            x.SellerIndustryId,
            x.BuyerIndustryId
        }).ToListAsync();
        var paid = await _db.Payments.AsNoTracking().Where(x => !x.IsDeleted &&
            x.Status == PaymentStatus.Paid &&
            (x.Transaction.SellerIndustryId == industryId || x.Transaction.BuyerIndustryId == industryId) &&
            x.PaymentDate >= start && x.PaymentDate < end).SumAsync(x => (decimal?)x.Amount) ?? 0;
        var total = transactions.Sum(x => x.TotalAmount);
        return new IndustryTransactionAnalyticsDto
        {
            Period = period,
            TransactionCount = transactions.Count,
            SellerTransactionCount = transactions.Count(x => x.SellerIndustryId == industryId),
            BuyerTransactionCount = transactions.Count(x => x.BuyerIndustryId == industryId),
            CompletedTransactionCount = transactions.Count(x => x.Status == TransactionStatus.Completed),
            TotalTransactionValue = total,
            CompletedTransactionValue = transactions.Where(x => x.Status == TransactionStatus.Completed).Sum(x => x.TotalAmount),
            PaidAmount = paid,
            OutstandingAmount = Math.Max(0, total - paid),
            CountByStatus = transactions.GroupBy(x => x.Status.ToString())
                .Select(x => new NamedMetricDto { Name = x.Key, Value = x.Count() }).ToList(),
            ValueTrend = transactions.GroupBy(x => PeriodKey(x.CreatedAt, period.GroupBy))
                .OrderBy(x => x.Key)
                .Select(x => new TimeSeriesMetricDto { Period = x.Key, Value = x.Sum(y => y.TotalAmount) }).ToList()
        };
    }

    public async Task<IndustrySustainabilityAnalyticsDto> GetSustainabilityAnalyticsAsync(
        AnalyticsPeriodDto period)
    {
        ValidatePeriod(period);
        var industryId = IndustryId();
        var today = DateOnly.FromDateTime(_clock.UtcNow);
        var esg = await _db.ESGProfiles.AsNoTracking().Where(x =>
            x.IndustryId == industryId && !x.IsDeleted)
            .OrderByDescending(x => x.ReportingYear).FirstOrDefaultAsync();
        var result = new IndustrySustainabilityAnalyticsDto
        {
            Period = period,
            EsgReportingYear = esg?.ReportingYear,
            WasteRecoveryTarget = esg?.WasteRecoveryTarget ?? 0,
            WasteRecoveryActual = esg?.WasteRecoveryActual ?? 0,
            CarbonReductionTarget = esg?.CarbonReductionTarget ?? 0,
            CarbonReductionActual = esg?.CarbonReductionActual ?? 0,
            RenewableEnergyTarget = esg?.RenewableEnergyTarget ?? 0,
            RenewableEnergyActual = esg?.RenewableEnergyActual ?? 0,
            WaterRecyclingTarget = esg?.WaterRecyclingTarget ?? 0,
            WaterRecyclingActual = esg?.WaterRecyclingActual ?? 0,
            EstimatedCarbonReduction = await _db.ExchangeMatches.AsNoTracking()
                .Where(x => !x.IsDeleted && x.MarketplaceListing.WasteInventory.Plant.IndustryId == industryId)
                .SumAsync(x => (decimal?)x.EstimatedCarbonReduction) ?? 0,
            CompletedCircularQuantity = await _db.Transactions.AsNoTracking()
                .Where(x => !x.IsDeleted && x.Status == TransactionStatus.Completed &&
                    (x.SellerIndustryId == industryId || x.BuyerIndustryId == industryId))
                .SumAsync(x => (decimal?)x.Quantity) ?? 0,
            ValidCertificates = await _db.ComplianceCertificates.AsNoTracking().CountAsync(x =>
                x.IndustryId == industryId && !x.IsDeleted && x.ExpiryDate >= today &&
                x.Status != "Revoked" && x.Status != "Suspended"),
            ExpiredCertificates = await _db.ComplianceCertificates.AsNoTracking().CountAsync(x =>
                x.IndustryId == industryId && !x.IsDeleted && x.ExpiryDate < today),
            ApprovedSubmissions = await _db.ComplianceSubmissions.AsNoTracking().CountAsync(x =>
                x.IndustryId == industryId && !x.IsDeleted && x.Status == "Approved"),
            OpenCorrectiveActions = await _db.CorrectiveActions.AsNoTracking().CountAsync(x =>
                x.ComplianceReview.ComplianceSubmission.IndustryId == industryId &&
                !x.IsDeleted && x.Status != "Closed")
        };
        return result;
    }

    private async Task<decimal> SumWaste(
        Guid industryId,
        System.Linq.Expressions.Expression<Func<backend.Models.Waste.WasteInventory, decimal>> selector) =>
        await _db.WasteInventories.AsNoTracking().Where(x =>
            x.Plant.IndustryId == industryId && !x.IsDeleted).SumAsync(selector);

    private Guid IndustryId() =>
        _currentUser.IsAuthenticated && _currentUser.IndustryId is Guid id && id != Guid.Empty
            ? id : throw new UnauthorizedAccessException("Current user is not associated with an industry.");

    private static void ValidatePeriod(AnalyticsPeriodDto period)
    {
        ArgumentNullException.ThrowIfNull(period);
        if (period.PeriodEnd < period.PeriodStart)
            throw new ArgumentException("Period end cannot precede period start.");
        if (period.GroupBy is not ("Day" or "Month" or "Quarter" or "Year"))
            throw new ArgumentException("GroupBy must be Day, Month, Quarter, or Year.");
    }

    private static string PeriodKey(DateTime value, string groupBy) => groupBy switch
    {
        "Day" => value.ToString("yyyy-MM-dd"),
        "Quarter" => $"{value:yyyy}-Q{((value.Month - 1) / 3) + 1}",
        "Year" => value.ToString("yyyy"),
        _ => value.ToString("yyyy-MM")
    };
}
