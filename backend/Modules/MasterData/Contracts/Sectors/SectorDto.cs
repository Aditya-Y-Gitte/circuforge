namespace backend.DTOs.Masters.Sectors;

/// <summary>
/// Represents an industry sector within the Circuforge platform.
///
/// Sectors are used to classify industries into broad
/// business domains such as Manufacturing, Automotive,
/// Electronics, Chemicals, or Pharmaceuticals.
/// </summary>
public class SectorDto
{
    /// <summary>
    /// Unique identifier of the sector.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Sector name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional description providing additional
    /// information about the sector.
    /// </summary>
    public string? Description { get; set; }
}
