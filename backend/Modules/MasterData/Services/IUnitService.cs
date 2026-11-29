using backend.DTOs.Admin.Unit;

namespace backend.Services.Admin;

public interface IUnitService
{
    Task<List<UnitResponse>>
        GetAllAsync();

    Task<UnitResponse>
        CreateAsync(
            CreateUnitRequest request);

    Task UpdateAsync(
        Guid id,
        UpdateUnitRequest request);

    Task DeleteAsync(
        Guid id);
}
