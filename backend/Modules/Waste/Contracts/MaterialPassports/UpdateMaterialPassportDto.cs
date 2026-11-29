namespace backend.DTOs.MaterialPassports;

/// <summary>Defines updated material quality data for an inventory passport.</summary>
public class UpdateMaterialPassportDto
{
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
