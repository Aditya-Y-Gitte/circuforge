namespace backend.DTOs.Analytics;

/// <summary>Represents ESG and circular-economy sustainability metrics.</summary>
public class IndustrySustainabilityAnalyticsDto
{
    public AnalyticsPeriodDto Period { get; set; } = new();
    public int? EsgReportingYear { get; set; }
    public decimal WasteRecoveryTarget { get; set; }
    public decimal WasteRecoveryActual { get; set; }
    public decimal CarbonReductionTarget { get; set; }
    public decimal CarbonReductionActual { get; set; }
    public decimal RenewableEnergyTarget { get; set; }
    public decimal RenewableEnergyActual { get; set; }
    public decimal WaterRecyclingTarget { get; set; }
    public decimal WaterRecyclingActual { get; set; }
    public decimal EstimatedCarbonReduction { get; set; }
    public decimal CompletedCircularQuantity { get; set; }
    public int ValidCertificates { get; set; }
    public int ExpiredCertificates { get; set; }
    public int ApprovedSubmissions { get; set; }
    public int OpenCorrectiveActions { get; set; }
}
