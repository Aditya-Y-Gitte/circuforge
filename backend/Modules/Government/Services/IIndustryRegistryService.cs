using backend.DTOs.Government.IndustryRegistry;

namespace backend.Services.Government;

/// <summary>
/// Provides Government Industry Registry operations.
/// </summary>
public interface IIndustryRegistryService
{
    /// <summary>
    /// Retrieves Industries matching the supplied filters.
    /// </summary>
    Task<IndustryRegistryResponseDto> GetIndustriesAsync(
            IndustryRegistryFilterDto filter);

    /// <summary>
    /// Retrieves detailed information for an Industry.
    /// </summary>
    Task<IndustryRegistryDetailsDto?> GetIndustryDetailsAsync(
            Guid industryId);
}
