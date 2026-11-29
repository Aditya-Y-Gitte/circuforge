namespace backend.DTOs.Masters.Locations;

/// <summary>
/// Represents a geographical location used
/// throughout the Circuforge platform.
///
/// Locations may be associated with:
/// - Industries
/// - Plants
/// - Waste generation sources
/// - Logistics tracking
/// - Regional analytics
/// </summary>
public class LocationDto
{
    /// <summary>
    /// Unique identifier of the location.
    /// </summary>
    public Guid Id { get; set; }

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
    /// Geographic latitude coordinate.
    /// </summary>
    public decimal? Latitude { get; set; }

    /// <summary>
    /// Geographic longitude coordinate.
    /// </summary>
    public decimal? Longitude { get; set; }
}
