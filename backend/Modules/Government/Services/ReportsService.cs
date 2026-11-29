using System.Text;
using backend.Data;
using backend.DTOs.Government.Reports;
using backend.Models.Government;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Government;

public sealed class ReportsService : IReportsService
{
    private readonly ApplicationDbContext _db;
    private readonly IGovernmentAccessGuard _guard;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ReportsService(ApplicationDbContext db, IGovernmentAccessGuard guard, ICurrentUserService currentUser, IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _guard = guard ?? throw new ArgumentNullException(nameof(guard));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<ReportsCenterResponseDto> GetReportsAsync()
    {
        _guard.RequireGovernmentUser();
        var monthStart = new DateTime(_clock.UtcNow.Year, _clock.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var recentEntities = await _db.GeneratedReports
                                    .AsNoTracking()
                                    .OrderByDescending(report =>
                                        report.GeneratedOn)
                                    .Take(20)
                                    .ToListAsync();

        var recent =
            recentEntities
                .Select(report =>
                    new RecentReportDto
                    {
                        Id = report.Id,

                        ReportName =
                            report.ReportName,

                        // Executed in memory, not translated to SQL.
                        ReportNumber =
                            report.Id
                                .ToString("N")
                                .Substring(0, 12)
                                .ToUpperInvariant(),

                        ReportingPeriod =
                            report.ReportingPeriod,

                        Jurisdiction =
                            string.IsNullOrWhiteSpace(
                                report.State)
                                ? "All India"
                                : report.State,

                        GeneratedBy =
                            report.GeneratedBy.ToString(),

                        GeneratedOn =
                            report.GeneratedOn,

                        Format =
                            report.Format
                    })
                .ToList();
                
        var definitions = Definitions();
        return new ReportsCenterResponseDto
        {
            Metrics = new ReportMetricsDto
            {
                AvailableReports = definitions.Count,
                GeneratedThisMonth = await _db.GeneratedReports.AsNoTracking().CountAsync(x => x.GeneratedOn >= monthStart),
                ScheduledReports = 0,
                ReportDownloads = 0
            },
            AvailableReports = definitions,
            RecentReports = recent,
            PreviewMetrics = new(),
            PreviewData = new()
        };
    }

    public Task<byte[]> GenerateReportAsync(GenerateReportRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.ReportType)) throw new ArgumentException("Report type is required.");
        EnsureCsv(request.ExportFormat);
        return GenerateAndRecordAsync(request.ReportType, request.ReportType + " Report", request.ReportingPeriod, request.State, request.Sector,
            new[] { ("Report Type", request.ReportType), ("Reporting Period", request.ReportingPeriod), ("State", request.State), ("Sector", request.Sector) });
    }

    public Task<byte[]> GenerateCustomReportAsync(CustomReportRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.ReportName)) throw new ArgumentException("Report name is required.");
        if (request.StartDate > request.EndDate) throw new ArgumentException("Start date cannot be greater than end date.");
        EnsureCsv(request.ExportFormat);
        return GenerateAndRecordAsync(request.ReportType, request.ReportName, $"{request.StartDate:yyyy-MM-dd} to {request.EndDate:yyyy-MM-dd}", request.State, request.Sector,
            new[] { ("Report Name", request.ReportName), ("Report Type", request.ReportType), ("Start Date", request.StartDate.ToString("O")), ("End Date", request.EndDate.ToString("O")), ("State", request.State), ("Sector", request.Sector) });
    }

    private async Task<byte[]> GenerateAndRecordAsync(string type, string name, string period, string state, string sector, IEnumerable<(string Field, string Value)> rows)
    {
        var userId = _guard.RequireGovernmentUser();
        var now = _clock.UtcNow;
        var csv = new StringBuilder("Field,Value\r\n");
        foreach (var row in rows) csv.Append(Csv(row.Field)).Append(',').Append(Csv(row.Value)).Append("\r\n");
        csv.Append(Csv("Generated On")).Append(',').Append(Csv(now.ToString("O"))).Append("\r\n");
        var bytes = Encoding.UTF8.GetBytes(csv.ToString());
        // FilePath intentionally records a logical name; the Console saves returned bytes locally.
        var report = new GeneratedReport
        {
            Id = Guid.NewGuid(), ReportName = name.Trim(), ReportType = type?.Trim() ?? "Custom",
            ReportingPeriod = period ?? "", State = state ?? "", Sector = sector ?? "",
            FilePath = $"government-reports/{Guid.NewGuid():N}.csv", Format = "CSV",
            GeneratedBy = userId, GeneratedOn = now
        };
        await _db.GeneratedReports.AddAsync(report);
        await _db.SaveChangesAsync();
        return bytes;
    }

    private static List<ReportDefinitionDto> Definitions() => new()
    {
        new() { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), ReportName = "Compliance Summary", Category = "Compliance", Description = "Industry compliance and corrective-action summary." },
        new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222222"), ReportName = "Waste Flow", Category = "Waste", Description = "Waste generation and circular exchange summary." },
        new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333333"), ReportName = "Industry Registry", Category = "Registry", Description = "Registered industries and plants summary." }
    };
    private static void EnsureCsv(string format)
    {
        if (!string.IsNullOrWhiteSpace(format) && !string.Equals(format, "CSV", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Only CSV export is currently supported.");
    }
    private static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
}
