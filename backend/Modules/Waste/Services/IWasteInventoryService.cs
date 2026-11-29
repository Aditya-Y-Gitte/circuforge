using backend.DTOs.Common;
using backend.DTOs.WasteInventory;

namespace backend.Services.Waste;

/// <summary>
/// Defines waste-inventory operations for the authenticated Industry.
/// </summary>
public interface IWasteInventoryService
{
    /// <summary>
    /// Retrieves a filtered and paginated list of waste inventory
    /// records owned by the current user's Industry.
    /// </summary>
    Task<PaginationResponseDto<WasteInventoryDto>> GetCurrentIndustryInventoryAsync(
        WasteInventorySearchDto request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a waste-inventory record for a Plant owned by the
    /// current user's Industry.
    /// </summary>
    Task<WasteInventoryDto> CreateInventoryAsync(
        CreateWasteInventoryDto request,
        CancellationToken cancellationToken = default);
}
