using backend.DTOs.ContactPersons;
using backend.DTOs.ESGProfiles;

namespace backend.DTOs.Industry;

/// <summary>Represents the authenticated industry's complete company profile.</summary>
public class IndustryProfileDto
{
    /// <summary>Gets or sets the organization identifier.</summary>
    public Guid OrganizationId { get; set; }
    /// <summary>Gets or sets the registered company name.</summary>
    public string CompanyName { get; set; } = string.Empty;
    /// <summary>Gets or sets the platform registration identifier.</summary>
    public string RegistrationId { get; set; } = string.Empty;
    /// <summary>Gets or sets the GSTIN.</summary>
    public string GSTIN { get; set; } = string.Empty;
    /// <summary>Gets or sets the CIN.</summary>
    public string CIN { get; set; } = string.Empty;
    /// <summary>Gets or sets the official email address.</summary>
    public string Email { get; set; } = string.Empty;
    /// <summary>Gets or sets the organization phone number.</summary>
    public string Phone { get; set; } = string.Empty;
    /// <summary>Gets or sets the optional website URL.</summary>
    public string? Website { get; set; }
    /// <summary>Gets or sets the registered address.</summary>
    public string RegisteredAddress { get; set; } = string.Empty;
    /// <summary>Gets or sets the founding year.</summary>
    public int FoundedYear { get; set; }
    /// <summary>Gets or sets the employee count.</summary>
    public int EmployeeCount { get; set; }
    /// <summary>Gets or sets the optional logo URL.</summary>
    public string? LogoUrl { get; set; }
    /// <summary>Gets or sets the organization status.</summary>
    public string Status { get; set; } = string.Empty;
    /// <summary>Gets or sets the sector identifier.</summary>
    public Guid SectorId { get; set; }
    /// <summary>Gets or sets the sector name.</summary>
    public string SectorName { get; set; } = string.Empty;
    /// <summary>Gets or sets the active primary contact, if one exists.</summary>
    public ContactPersonDto? PrimaryContact { get; set; }
    /// <summary>Gets or sets the latest active ESG profile, if one exists.</summary>
    public ESGProfileDto? ESGProfile { get; set; }
}
