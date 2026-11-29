using backend.DTOs.MaterialPassports;

namespace backend.Services.Waste;

/// <summary>Defines material-passport operations scoped to the current industry.</summary>
public interface IMaterialPassportService
{
    Task<MaterialPassportDto?> GetForInventoryAsync(Guid inventoryId);
    Task<MaterialPassportDto> CreateForInventoryAsync(
        Guid inventoryId,
        CreateMaterialPassportDto request);
    Task<MaterialPassportDto> UpdateForInventoryAsync(
        Guid inventoryId,
        UpdateMaterialPassportDto request);
}
