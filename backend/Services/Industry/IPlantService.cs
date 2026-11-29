using backend.DTOs.Plants;

namespace backend.Services.Industries;

/// <summary>Defines plant operations scoped to the authenticated industry.</summary>
public interface IPlantService
{
    /// <summary>Lists active plants belonging to the current industry.</summary>
    Task<List<PlantDto>> GetCurrentIndustryPlantsAsync(
        CancellationToken cancellationToken = default);
    /// <summary>Creates a plant for the current industry.</summary>
    Task<PlantDto> CreateForCurrentIndustryAsync(
        CreatePlantDto dto,
        CancellationToken cancellationToken = default);
    /// <summary>Updates a plant owned by the current industry.</summary>
    Task<PlantDto> UpdateForCurrentIndustryAsync(
        Guid id,
        UpdatePlantDto dto,
        CancellationToken cancellationToken = default);
}
