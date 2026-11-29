namespace backend.DTOs.Masters.Sectors;

/// <summary>
/// Represents the information required to create
/// a new industry sector.
/// </summary>
public class CreateSectorDto
{
    /// <summary>
    /// Name of the sector.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Detailed description of the sector.
    /// </summary>
    public string? Description { get; set; }
}
