namespace backend.DTOs.Analytics;

/// <summary>Defines the reporting period used by Industry analytics.</summary>
public class AnalyticsPeriodDto
{
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public string GroupBy { get; set; } = "Month";
}

/// <summary>Represents one named decimal metric.</summary>
public class NamedMetricDto
{
    public string Name { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

/// <summary>Represents one grouped time-series metric.</summary>
public class TimeSeriesMetricDto
{
    public string Period { get; set; } = string.Empty;
    public decimal Value { get; set; }
}
