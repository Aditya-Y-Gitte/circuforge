namespace backend.DTOs.Analytics;

/// <summary>Represents buyer and seller transaction analytics.</summary>
public class IndustryTransactionAnalyticsDto
{
    public AnalyticsPeriodDto Period { get; set; } = new();
    public int TransactionCount { get; set; }
    public int SellerTransactionCount { get; set; }
    public int BuyerTransactionCount { get; set; }
    public int CompletedTransactionCount { get; set; }
    public decimal TotalTransactionValue { get; set; }
    public decimal CompletedTransactionValue { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public List<NamedMetricDto> CountByStatus { get; set; } = new();
    public List<TimeSeriesMetricDto> ValueTrend { get; set; } = new();
}
