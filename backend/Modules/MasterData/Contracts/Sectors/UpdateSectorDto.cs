namespace backend.DTOs.Masters.Sectors;

/// <summary>
/// Represents information used to update
/// an existing industry sector.
/// </summary>
public class UpdateSectorDto
{
    /// <summary>
    /// Updated sector name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Updated sector description.
    /// </summary>
    public string? Description { get; set; }
}
