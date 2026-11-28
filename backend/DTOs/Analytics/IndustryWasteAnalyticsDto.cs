namespace backend.DTOs.Analytics;

/// <summary>Represents Industry waste generation and availability analytics.</summary>
public class IndustryWasteAnalyticsDto
{
    public AnalyticsPeriodDto Period { get; set; } = new();
    public decimal TotalQuantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal AvailableQuantity { get; set; }
    public List<NamedMetricDto> ByPlant { get; set; } = new();
    public List<NamedMetricDto> ByWasteType { get; set; } = new();
    public List<NamedMetricDto> ByCategory { get; set; } = new();
    public List<NamedMetricDto> ByStatus { get; set; } = new();
    public List<TimeSeriesMetricDto> Trend { get; set; } = new();
}
