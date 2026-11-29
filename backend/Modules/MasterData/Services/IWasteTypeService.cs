using backend.DTOs.Common;
using backend.DTOs.Masters.WasteTypes;

namespace backend.Services.Masters;

/// <summary>
/// Provides operations for managing waste types.
///
/// Waste types belong to a parent waste category
/// and represent specific waste materials.
/// </summary>
public interface IWasteTypeService
{
    /// <summary>
    /// Retrieves all active waste types.
    /// </summary>
    Task<List<WasteTypeDto>> GetAllAsync();

    /// <summary>
    /// Retrieves a waste type by its identifier.
    /// </summary>
    Task<WasteTypeDto?> GetByIdAsync(
        Guid id);

    /// <summary>
    /// Retrieves paginated waste type records.
    /// </summary>
    Task<PaginationResponseDto<WasteTypeDto>>
        GetPagedAsync(
            PaginationRequestDto request);

    /// <summary>
    /// Creates a new waste type.
    ///
    /// The waste type will be linked to the
    /// specified waste category.
    /// </summary>
    /// <param name="dto">
    /// Waste type information.
    /// </param>
    /// <returns>
    /// Newly created waste type.
    /// </returns>
    Task<WasteTypeDto> CreateAsync(
        CreateWasteTypeDto dto);

    /// <summary>
    /// Updates an existing waste type.
    /// </summary>
    /// <param name="id">
    /// Waste type identifier.
    /// </param>
    /// <param name="dto">
    /// Updated waste type information.
    /// </param>
    /// <returns>
    /// Updated waste type.
    /// </returns>
    Task<WasteTypeDto> UpdateAsync(
        Guid id,
        UpdateWasteTypeDto dto);

    /// <summary>
    /// Performs a soft delete on a waste type.
    ///
    /// The record remains in the database
    /// but is excluded from normal queries.
    /// </summary>
    /// <param name="id">
    /// Waste type identifier.
    /// </param>
    /// <returns>
    /// True if deletion succeeds.
    /// </returns>
    Task<bool> DeleteAsync(
        Guid id);
}
