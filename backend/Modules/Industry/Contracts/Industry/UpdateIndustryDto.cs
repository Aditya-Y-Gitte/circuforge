namespace backend.DTOs.Industry;

/// <summary>
/// Represents information used to update
/// an existing industry profile.
/// </summary>
public class UpdateIndustryDto
{
    public string CompanyName { get; set; } = string.Empty;

    public string GSTIN { get; set; } = string.Empty;

    public string CIN { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string? Website { get; set; }

    public string RegisteredAddress { get; set; } = string.Empty;

    public int FoundedYear { get; set; }

    public int EmployeeCount { get; set; }

    public Guid SectorId { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? LogoUrl { get; set; }
}
