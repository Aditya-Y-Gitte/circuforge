using backend.DTOs.Common;
using backend.DTOs.ESGProfiles;

namespace backend.Services.Industry;

/// <summary>
/// Defines operations for managing industry ESG profiles.
///
/// ESG profiles store yearly environmental, social, and
/// governance targets and actual performance measurements
/// for registered industries.
/// </summary>
public interface IESGProfileService
{
    /// <summary>
    /// Retrieves all active ESG profiles.
    ///
    /// Soft-deleted profiles are excluded from the result.
    /// </summary>
    /// <returns>
    /// A collection containing all active ESG profiles.
    /// </returns>
    Task<List<ESGProfileDto>> GetAllAsync();

    /// <summary>
    /// Retrieves an active ESG profile by its unique identifier.
    /// </summary>
    /// <param name="id">
    /// Unique identifier of the ESG profile.
    /// </param>
    /// <returns>
    /// The matching ESG profile when found; otherwise, null.
    /// </returns>
    Task<ESGProfileDto?> GetByIdAsync(
        Guid id);

    /// <summary>
    /// Retrieves active ESG profiles using pagination,
    /// searching, and sorting.
    ///
    /// Search can be performed using the associated industry
    /// name or reporting year.
    /// </summary>
    /// <param name="request">
    /// Pagination, search, and sorting options.
    /// </param>
    /// <returns>
    /// A paginated collection of active ESG profiles.
    /// </returns>
    Task<PaginationResponseDto<ESGProfileDto>>
        GetPagedAsync(
            PaginationRequestDto request);

    /// <summary>
    /// Retrieves all active ESG profiles belonging
    /// to a specific industry.
    /// </summary>
    /// <param name="industryId">
    /// Unique identifier of the industry.
    /// </param>
    /// <returns>
    /// ESG profiles belonging to the selected industry,
    /// ordered by reporting year in descending order.
    /// </returns>
    Task<List<ESGProfileDto>> GetByIndustryIdAsync(
        Guid industryId);

    /// <summary>
    /// Creates an ESG profile for an active industry.
    ///
    /// Only one active ESG profile is allowed for an
    /// industry for a particular reporting year.
    /// </summary>
    /// <param name="dto">
    /// Information required to create the ESG profile.
    /// </param>
    /// <returns>
    /// The newly created ESG profile.
    /// </returns>
    Task<ESGProfileDto> CreateAsync(
        CreateESGProfileDto dto);

    /// <summary>
    /// Updates an existing active ESG profile.
    ///
    /// The profile remains associated with its original
    /// industry.
    /// </summary>
    /// <param name="id">
    /// Unique identifier of the ESG profile.
    /// </param>
    /// <param name="dto">
    /// Updated ESG targets and actual measurements.
    /// </param>
    /// <returns>
    /// The updated ESG profile.
    /// </returns>
    Task<ESGProfileDto> UpdateAsync(
        Guid id,
        UpdateESGProfileDto dto);

    /// <summary>
    /// Soft deletes an active ESG profile.
    ///
    /// The record remains in the database but is excluded
    /// from ordinary ESG profile queries.
    /// </summary>
    /// <param name="id">
    /// Unique identifier of the ESG profile.
    /// </param>
    /// <returns>
    /// True when the profile is successfully soft deleted.
    /// </returns>
    Task<bool> DeleteAsync(
        Guid id);
}
