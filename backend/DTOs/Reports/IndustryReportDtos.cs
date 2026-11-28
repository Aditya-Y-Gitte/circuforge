using backend.DTOs.Analytics;

namespace backend.DTOs.Reports;

/// <summary>Requests a live JSON Industry report without persistence.</summary>
public class GenerateIndustryReportDto
{
    public string ReportType { get; set; } = "Combined";
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public string GroupBy { get; set; } = "Month";
    public string Format { get; set; } = "Json";
}

/// <summary>Defines optional report-history filters. No history is persisted currently.</summary>
public class IndustryReportSearchDto
{
    public string? ReportType { get; set; }
    public DateOnly? PeriodStart { get; set; }
    public DateOnly? PeriodEnd { get; set; }
}

/// <summary>Represents a live generated Industry report.</summary>
public class IndustryReportDto
{
    public Guid ReportId { get; set; }
    public string ReportName { get; set; } = string.Empty;
    public string ReportType { get; set; } = string.Empty;
    public string Format { get; set; } = "Json";
    public Guid IndustryId { get; set; }
    public string IndustryName { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public AnalyticsPeriodDto Period { get; set; } = new();
    public IndustryDashboardAnalyticsDto? Dashboard { get; set; }
    public IndustryWasteAnalyticsDto? Waste { get; set; }
    public IndustryTransactionAnalyticsDto? Transactions { get; set; }
    public IndustrySustainabilityAnalyticsDto? Sustainability { get; set; }
}
