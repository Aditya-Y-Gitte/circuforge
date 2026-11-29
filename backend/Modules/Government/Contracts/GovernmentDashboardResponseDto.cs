namespace backend.DTOs.Government.Dashboard;

public class GovernmentDashboardResponseDto
{
    public DashboardMetricsDto Metrics { get; set; }
        = new();

    public List<StateCircularityDto> StateCircularity { get; set; }
        = new();

    public List<MaterialFlowDto> MaterialFlows { get; set; }
        = new();

    public List<ComplianceAlertDto> ComplianceAlerts { get; set; }
        = new();

    public List<GovernmentActivityDto> RecentActivities { get; set; }
        = new();
}

public class DashboardMetricsDto
{
    public int RegisteredIndustries { get; set; }

    public int RegisteredPlants { get; set; }

    public decimal WasteExchangeVolume { get; set; }

    public decimal CompliancePercentage { get; set; }

    public decimal CircularityScore { get; set; }

    public decimal WasteRecovered { get; set; }

    public decimal CarbonReduction { get; set; }

    public int CompletedTransactions { get; set; }

    public int PendingComplianceIssues { get; set; }
}

public class StateCircularityDto
{
    public string StateCode { get; set; }
        = string.Empty;

    public string StateName { get; set; }
        = string.Empty;

    public decimal CircularityScore { get; set; }
}

public class MaterialFlowDto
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

public class ComplianceAlertDto
{
    public Guid Id { get; set; }

    public string Title { get; set; }
        = string.Empty;

    public string IndustryName { get; set; }
        = string.Empty;

    public string State { get; set; }
        = string.Empty;

    public string Priority { get; set; }
        = string.Empty;

    public string Detail { get; set; }
        = string.Empty;
}

public class GovernmentActivityDto
{
    public string Title { get; set; }
        = string.Empty;

    public string Description { get; set; }
        = string.Empty;

    public DateTime ActivityDate { get; set; }

    public string ActivityType { get; set; }
        = string.Empty;
}
