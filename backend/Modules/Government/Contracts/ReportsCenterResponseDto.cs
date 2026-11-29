
namespace backend.DTOs.Government.Reports;

public class ReportsCenterResponseDto
{
    public ReportMetricsDto Metrics { get; set; }
        = new();

    public List<ReportDefinitionDto> AvailableReports { get; set; }
        = new();

    public List<RecentReportDto> RecentReports { get; set; }
        = new();

    public List<ReportPreviewMetricDto> PreviewMetrics { get; set; }
        = new();

    public List<ReportPreviewRowDto> PreviewData { get; set; }
        = new();
}

public class ReportMetricsDto
{
    public int AvailableReports { get; set; }

    public int GeneratedThisMonth { get; set; }

    public int ScheduledReports { get; set; }

    public int ReportDownloads { get; set; }
}

public class ReportDefinitionDto
{
    public Guid Id { get; set; }

    public string ReportName { get; set; }
        = string.Empty;

    public string Category { get; set; }
        = string.Empty;

    public string Description { get; set; }
        = string.Empty;
}

public class RecentReportDto
{
    public Guid Id { get; set; }

    public string ReportName { get; set; }
        = string.Empty;

    public string ReportNumber { get; set; }
        = string.Empty;

    public string ReportingPeriod { get; set; }
        = string.Empty;

    public string Jurisdiction { get; set; }
        = string.Empty;

    public string GeneratedBy { get; set; }
        = string.Empty;

    public DateTime GeneratedOn { get; set; }

    public string Format { get; set; }
        = string.Empty;
}

public class ReportPreviewMetricDto
{
    public string MetricName { get; set; }
        = string.Empty;

    public string MetricValue { get; set; }
        = string.Empty;
}

public class ReportPreviewRowDto
{
    public string Metric { get; set; }
        = string.Empty;

    public string CurrentValue { get; set; }
        = string.Empty;

    public string PreviousValue { get; set; }
        = string.Empty;

    public string Change { get; set; }
        = string.Empty;
}

public class GenerateReportRequestDto
{
    public string ReportType { get; set; }
        = string.Empty;

    public string ReportingPeriod { get; set; }
        = string.Empty;

    public string State { get; set; }
        = string.Empty;

    public string Sector { get; set; }
        = string.Empty;

    public string ExportFormat { get; set; }
        = string.Empty;
}

public class CustomReportRequestDto
{
    public string ReportName { get; set; }
        = string.Empty;

    public string ReportType { get; set; }
        = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public string State { get; set; }
        = string.Empty;

    public string Sector { get; set; }
        = string.Empty;

    public string ExportFormat { get; set; }
        = string.Empty;
}

public class ReportDownloadDto
{
    public Guid ReportId { get; set; }

    public string FileName { get; set; }
        = string.Empty;

    public string FileUrl { get; set; }
        = string.Empty;

    public string Format { get; set; }
        = string.Empty;

    public DateTime GeneratedOn { get; set; }
}
