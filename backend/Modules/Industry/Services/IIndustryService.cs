using backend.DTOs.Industry;

namespace backend.Services.Industries;

/// <summary>Defines authenticated industry-profile operations.</summary>
public interface IIndustryService
{
    /// <summary>Retrieves the current user's company profile.</summary>
    Task<IndustryProfileDto> GetCurrentProfileAsync();

    /// <summary>Updates the current user's editable company-profile data.</summary>
    Task<IndustryProfileDto> UpdateCurrentProfileAsync(UpdateIndustryProfileDto dto);
}
