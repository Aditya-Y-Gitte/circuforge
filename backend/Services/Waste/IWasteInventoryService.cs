using backend.DTOs.Common;
using backend.DTOs.WasteInventory;
namespace backend.Services.Waste;
/// <summary>Defines current-industry waste-inventory queries.</summary>
public interface IWasteInventoryService
{
    Task<PaginationResponseDto<WasteInventoryDto>> GetCurrentIndustryInventoryAsync(WasteInventorySearchDto request);
}
