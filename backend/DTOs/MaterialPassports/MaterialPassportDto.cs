namespace backend.DTOs.MaterialPassports;
/// <summary>Represents material quality, composition, and handling information.</summary>
public class MaterialPassportDto
{
    public Guid Id { get; set; }
    public string SourceProcess { get; set; } = string.Empty;
    public string Composition { get; set; } = string.Empty;
    public decimal PurityPercentage { get; set; }
    public decimal MoisturePercentage { get; set; }
    public decimal? CarbonFootprint { get; set; }
    public string? EnvironmentalImpact { get; set; }
    public string? RecommendedUseCases { get; set; }
    public string? HandlingInstructions { get; set; }
    public string? StorageRequirements { get; set; }
    public string? Remarks { get; set; }
}
