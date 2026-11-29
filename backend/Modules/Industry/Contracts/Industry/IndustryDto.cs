namespace backend.DTOs.Industry;

/// <summary>
/// Represents summary information about an industry
/// registered within the Circuforge platform.
///
/// This DTO is commonly used in listings,
/// searches, and dropdown selections.
/// </summary>
public class IndustryDto
{
    /// <summary>
    /// Unique identifier of the industry.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Registered company name.
    /// </summary>
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>
    /// Internal registration identifier.
    /// </summary>
    public string RegistrationId { get; set; } = string.Empty;

    /// <summary>
    /// GSTIN issued to the organization.
    /// </summary>
    public string GSTIN { get; set; } = string.Empty;

    /// <summary>
    /// Corporate Identification Number.
    /// </summary>
    public string CIN { get; set; } = string.Empty;

    /// <summary>
    /// Official company email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Primary contact number.
    /// </summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Industry sector identifier.
    /// </summary>
    public Guid SectorId { get; set; }

    /// <summary>
    /// Industry sector name.
    /// </summary>
    public string SectorName { get; set; } = string.Empty;

    /// <summary>
    /// Current registration status.
    /// </summary>
    public string Status { get; set; } = string.Empty;
}
