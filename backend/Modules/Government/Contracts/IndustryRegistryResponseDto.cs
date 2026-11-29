
namespace backend.DTOs.Government.IndustryRegistry;

public class IndustryRegistryResponseDto
{
    public IndustryRegistryMetricsDto Metrics { get; set; }
        = new();

    public List<IndustryRegistryDto> Industries { get; set; }
        = new();

    public List<IndustryStateAnalyticsDto> StateAnalytics { get; set; }
        = new();

    public List<IndustrySectorAnalyticsDto> SectorAnalytics { get; set; }
        = new();
}

public class IndustryRegistryMetricsDto
{
    public int RegisteredIndustries { get; set; }

    public int RegisteredPlants { get; set; }

    public int ActiveIndustries { get; set; }

    public int IndustriesUnderReview { get; set; }
}

public class IndustryRegistryDto
{
    public Guid IndustryId { get; set; }

    public string CompanyName { get; set; }
        = string.Empty;

    public string RegistrationId { get; set; }
        = string.Empty;

    public string GSTIN { get; set; }
        = string.Empty;

    public string SectorName { get; set; }
        = string.Empty;

    public string State { get; set; }
        = string.Empty;

    public int PlantCount { get; set; }

    public int WasteListingCount { get; set; }

    public decimal CompliancePercentage { get; set; }

    public string Status { get; set; }
        = string.Empty;
}

public class IndustryRegistryDetailsDto
{
    public Guid IndustryId { get; set; }

    public string CompanyName { get; set; }
        = string.Empty;

    public string RegistrationId { get; set; }
        = string.Empty;

    public string GSTIN { get; set; }
        = string.Empty;

    public string SectorName { get; set; }
        = string.Empty;

    public string State { get; set; }
        = string.Empty;

    public string ContactPerson { get; set; }
        = string.Empty;

    public string Email { get; set; }
        = string.Empty;

    public int PlantCount { get; set; }

    public int WasteListings { get; set; }

    public int CompletedExchanges { get; set; }

    public decimal CompliancePercentage { get; set; }

    public string WasteRecovered { get; set; }
        = string.Empty;

    public string Status { get; set; }
        = string.Empty;

    public DateTime RegisteredOn { get; set; }
}

public class IndustryStateAnalyticsDto
{
    public string StateName { get; set; }
        = string.Empty;

    public int IndustryCount { get; set; }
}

public class IndustrySectorAnalyticsDto
{
    public string SectorName { get; set; }
        = string.Empty;

    public int IndustryCount { get; set; }
}

public class IndustryRegistryFilterDto
{
    public string? SearchText { get; set; }

    public string? Sector { get; set; }

    public string? State { get; set; }

    public string? Status { get; set; }

    public string? ComplianceBand { get; set; }
}
