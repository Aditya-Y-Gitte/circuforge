using backend.DTOs.Admin.WasteCategory;

namespace backend.Services.Admin;

public interface IWasteCategoryService
{
    Task<List<WasteCategoryResponse>>
        GetAllAsync();

    Task<WasteCategoryResponse>
        CreateAsync(
            CreateWasteCategoryRequest request);

    Task UpdateAsync(
        Guid id,
        UpdateWasteCategoryRequest request);

    Task DeleteAsync(Guid id);
}
