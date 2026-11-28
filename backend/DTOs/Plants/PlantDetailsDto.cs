namespace backend.DTOs.Plants;

/// <summary>
/// Represents detailed plant information.
///
/// Used by plant profile and administration views.
/// </summary>
public class PlantDetailsDto : PlantDto
{
    /// <summary>
    /// Geographic latitude coordinate.
    /// </summary>
    public decimal? Latitude { get; set; }

    /// <summary>
    /// Geographic longitude coordinate.
    /// </summary>
    public decimal? Longitude { get; set; }

    /// <summary>
    /// Total number of contact persons associated
    /// with the plant.
    /// </summary>
    public int ContactCount { get; set; }

    /// <summary>
    /// Date the plant record was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Date the plant record was last modified.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
}