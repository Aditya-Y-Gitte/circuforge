using backend.DTOs.Common;
using backend.DTOs.Masters.Locations;

namespace backend.Services.Masters;

/// <summary>
/// Provides operations for managing locations.
///
/// Locations represent geographical regions
/// used throughout the platform.
/// </summary>
public interface ILocationService
{
    /// <summary>
    /// Retrieves all active locations.
    /// </summary>
    Task<List<LocationDto>> GetAllAsync();

    /// <summary>
    /// Retrieves a location by its identifier.
    /// </summary>
    Task<LocationDto?> GetByIdAsync(
        Guid id);

    /// <summary>
    /// Retrieves paginated location records.
    /// </summary>
    Task<PaginationResponseDto<LocationDto>>
        GetPagedAsync(
            PaginationRequestDto request);

    /// <summary>
    /// Creates a new location.
    /// </summary>
    Task<LocationDto> CreateAsync(
        CreateLocationDto dto);

    /// <summary>
    /// Updates an existing location.
    /// </summary>
    Task<LocationDto> UpdateAsync(
        Guid id,
        UpdateLocationDto dto);

    /// <summary>
    /// Performs a soft delete on a location.
    /// </summary>
    Task<bool> DeleteAsync(
        Guid id);
}
