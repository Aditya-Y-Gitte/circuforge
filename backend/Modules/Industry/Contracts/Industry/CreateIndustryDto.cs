namespace backend.DTOs.Industry;

/// <summary>
/// Represents information required to register
/// a new industry.
/// </summary>
public class CreateIndustryDto
{
    /// <summary>
    /// Company name.
    /// </summary>
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>
    /// Internal registration identifier.
    /// </summary>
    public string RegistrationId { get; set; } = string.Empty;

    /// <summary>
    /// GSTIN number.
    /// </summary>
    public string GSTIN { get; set; } = string.Empty;

    /// <summary>
    /// Corporate Identification Number.
    /// </summary>
    public string CIN { get; set; } = string.Empty;

    /// <summary>
    /// Official email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Contact phone number.
    /// </summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Company website URL.
    /// </summary>
    public string? Website { get; set; }

    /// <summary>
    /// Registered address.
    /// </summary>
    public string RegisteredAddress { get; set; } = string.Empty;

    /// <summary>
    /// Year the company was established.
    /// </summary>
    public int FoundedYear { get; set; }

    /// <summary>
    /// Number of employees.
    /// </summary>
    public int EmployeeCount { get; set; }

    /// <summary>
    /// Associated sector identifier.
    /// </summary>
    public Guid SectorId { get; set; }

    /// <summary>
    /// Company logo URL.
    /// </summary>
    public string? LogoUrl { get; set; }
}
