
namespace backend.DTOs.Government.WasteMonitoring;

public class WasteMonitoringResponseDto
{
    public WasteMonitoringMetricsDto Metrics { get; set; }
        = new();

    public List<WasteMovementDto> WasteMovements { get; set; }
        = new();

    public List<WasteRouteDto> TopRoutes { get; set; }
        = new();

    public List<WasteSectorAnalyticsDto> SectorAnalytics { get; set; }
        = new();

    public List<WasteDistributionDto> WasteDistribution { get; set; }
        = new();
}

public class WasteMonitoringMetricsDto
{
    public decimal TotalWasteGenerated { get; set; }

    public decimal TotalWasteExchanged { get; set; }

    public decimal TotalWasteRecovered { get; set; }

    public int ActiveMovements { get; set; }
}

public class WasteMovementDto
{
    public Guid Id { get; set; }

    public string TransactionNumber { get; set; }
        = string.Empty;

    public string MaterialName { get; set; }
        = string.Empty;

    public string SectorName { get; set; }
        = string.Empty;

    public string SourceIndustry { get; set; }
        = string.Empty;

    public string SourceState { get; set; }
        = string.Empty;

    public string DestinationIndustry { get; set; }
        = string.Empty;

    public string DestinationState { get; set; }
        = string.Empty;

    public decimal Quantity { get; set; }

    public decimal DistanceKm { get; set; }

    public DateTime MovementDate { get; set; }

    public string Status { get; set; }
        = string.Empty;

    public string? TransporterName { get; set; }

    public string? VehicleNumber { get; set; }
}

public class WasteRouteDto
{
    public string MaterialName { get; set; }
        = string.Empty;

    public string SourceState { get; set; }
        = string.Empty;

    public string DestinationState { get; set; }
        = string.Empty;

    public decimal Quantity { get; set; }

    public decimal ProgressPercentage { get; set; }
}

public class WasteSectorAnalyticsDto
{
    public string SectorName { get; set; }
        = string.Empty;

    public decimal QuantityGenerated { get; set; }
}

public class WasteDistributionDto
{
    public string WasteType { get; set; }
        = string.Empty;

    public decimal Percentage { get; set; }
}

public class WasteMovementDetailsDto
{
    public Guid Id { get; set; }

    public string TransactionNumber { get; set; }
        = string.Empty;

    public string MaterialName { get; set; }
        = string.Empty;

    public string SourceIndustry { get; set; }
        = string.Empty;

    public string SourceState { get; set; }
        = string.Empty;

    public string DestinationIndustry { get; set; }
        = string.Empty;

    public string DestinationState { get; set; }
        = string.Empty;

    public decimal Quantity { get; set; }

    public decimal DistanceKm { get; set; }

    public DateTime MovementDate { get; set; }

    public string Status { get; set; }
        = string.Empty;

    public string TransporterName { get; set; }
        = string.Empty;

    public string VehicleNumber { get; set; }
        = string.Empty;
}

public class WasteMonitoringFilterDto
{
    public string? SearchText { get; set; }

    public string? WasteType { get; set; }

    public string? Sector { get; set; }

    public string? SourceState { get; set; }

    public string? Status { get; set; }
}
