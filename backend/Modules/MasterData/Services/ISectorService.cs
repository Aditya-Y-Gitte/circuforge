using backend.DTOs.Admin.Sector;

namespace backend.Services.Admin;

public interface ISectorService
{
    Task<List<SectorResponse>>
        GetAllAsync();

    Task<SectorResponse>
        CreateAsync(
            CreateSectorRequest request);

    Task UpdateAsync(
        Guid id,
        UpdateSectorRequest request);

    Task DeleteAsync(Guid id);
}
