namespace backend.DTOs.Industry;

/// <summary>
/// Represents the temporary industry-registration request.
///
/// A successful registration creates the industry,
/// its primary plant, and its primary contact person.
///
/// This contract will eventually be replaced by the
/// dedicated registration and approval workflow.
/// </summary>
public class RegisterIndustryRequestDTO
{
    // Industry information

    /// <summary>
    /// Gets or sets the legally registered company name.
    /// </summary>
    public string CompanyName { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the Goods and Services Tax
    /// Identification Number.
    /// </summary>
    public string GSTIN { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the Corporate Identification Number.
    /// </summary>
    public string CIN { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the official company email address.
    /// </summary>
    public string Email { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the primary company phone number.
    /// </summary>
    public string Phone { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the legally registered company address.
    /// </summary>
    public string RegisteredAddress { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the identifier of the company's sector.
    /// </summary>
    public Guid SectorId { get; set; }

    /// <summary>
    /// Gets or sets the optional company website URL.
    /// </summary>
    public string? Website { get; set; }

    /// <summary>
    /// Gets or sets the year in which the company was founded.
    /// </summary>
    public int FoundedYear { get; set; }

    /// <summary>
    /// Gets or sets the total company employee count.
    /// </summary>
    public int EmployeeCount { get; set; }

    /// <summary>
    /// Gets or sets the optional company logo URL.
    /// </summary>
    public string? LogoUrl { get; set; }

    // Primary plant information

    /// <summary>
    /// Gets or sets the name of the primary plant.
    /// </summary>
    public string PlantName { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the unique code assigned
    /// to the primary plant.
    /// </summary>
    public string PlantCode { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the classification of the primary plant.
    /// </summary>
    public string PlantType { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the physical address of the primary plant.
    /// </summary>
    public string PlantAddress { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the annual capacity of the primary plant.
    /// </summary>
    public decimal AnnualCapacity { get; set; }

    /// <summary>
    /// Gets or sets the number of employees working
    /// at the primary plant.
    /// </summary>
    public int PlantEmployeeCount { get; set; }

    /// <summary>
    /// Gets or sets the optional latitude of the primary plant.
    /// </summary>
    public decimal? Latitude { get; set; }

    /// <summary>
    /// Gets or sets the optional longitude of the primary plant.
    /// </summary>
    public decimal? Longitude { get; set; }

    // Primary contact information

    /// <summary>
    /// Gets or sets the full name of the primary contact.
    /// </summary>
    public string ContactName { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the email address of the primary contact.
    /// </summary>
    public string ContactEmail { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the phone number of the primary contact.
    /// </summary>
    public string ContactPhone { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the designation of the primary contact.
    /// </summary>
    public string Designation { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the password for the organization administrator account.
    /// </summary>
    public string Password { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the password confirmation.
    /// </summary>
    public string ConfirmPassword { get; set; }
        = string.Empty;
}