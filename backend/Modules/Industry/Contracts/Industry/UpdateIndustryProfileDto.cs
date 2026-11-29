using backend.DTOs.ContactPersons;
using backend.DTOs.ESGProfiles;

namespace backend.DTOs.Industry;

/// <summary>
/// Represents fields an authenticated industry user may update.
/// RegistrationId, GSTIN, CIN, SectorId, FoundedYear, and Status are immutable here.
/// </summary>
public class UpdateIndustryProfileDto
{
    /// <summary>Gets or sets the updated company name.</summary>
    public string CompanyName { get; set; } = string.Empty;
    /// <summary>Gets or sets the updated email address.</summary>
    public string Email { get; set; } = string.Empty;
    /// <summary>Gets or sets the updated phone number.</summary>
    public string Phone { get; set; } = string.Empty;
    /// <summary>Gets or sets the optional website URL.</summary>
    public string? Website { get; set; }
    /// <summary>Gets or sets the registered address.</summary>
    public string RegisteredAddress { get; set; } = string.Empty;
    /// <summary>Gets or sets the employee count.</summary>
    public int EmployeeCount { get; set; }
    /// <summary>Gets or sets the optional logo URL.</summary>
    public string? LogoUrl { get; set; }
    /// <summary>Gets or sets an optional primary-contact update.</summary>
    public UpdatePrimaryContactDto? PrimaryContact { get; set; }
    /// <summary>Gets or sets an optional ESG-profile upsert.</summary>
    public UpdateESGProfileDto? ESGProfile { get; set; }
}
