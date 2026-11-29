using backend.Models.Common;

namespace backend.Models.Masters;

/// <summary>
/// Geographic master data.
///
/// Used for:
/// - Industry Registration
/// - Plant Locations
/// - Logistics
/// - Government Analytics
/// </summary>
public class Location : BaseEntity
{
    /// <summary>
    /// Country name.
    /// </summary>
    public string Country { get; set; }
        = string.Empty;

    /// <summary>
    /// State name.
    /// </summary>
    public string State { get; set; }
        = string.Empty;

    /// <summary>
    /// District name.
    /// </summary>
    public string? District { get; set; }

    /// <summary>
    /// City name.
    /// </summary>
    public string City { get; set; }
        = string.Empty;

    /// <summary>
    /// Postal code.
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
