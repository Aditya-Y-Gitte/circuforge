namespace backend.DTOs.Masters.Locations;

/// <summary>
/// Represents information required to create
/// a new location record.
/// </summary>
public class CreateLocationDto
{
    /// <summary>
    /// Country name.
    /// </summary>
    public string Country { get; set; } = string.Empty;

    /// <summary>
    /// State or province name.
    /// </summary>
    public string State { get; set; } = string.Empty;

    /// <summary>
    /// District name.
    /// </summary>
    public string? District { get; set; }

    /// <summary>
    /// City name.
    /// </summary>
    public string City { get; set; } = string.Empty;

    /// <summary>
    /// Postal or ZIP code.
    /// </summary>
    public string? PostalCode { get; set; }

    /// <summary>
    /// Latitude coordinate.
    /// </summary>
    public decimal? Latitude { get; set; }

    /// <summary>
    /// Longitude coordinate.
    /// </summary>
    public decimal? Longitude { get; set; }
}
