namespace backend.DTOs.Masters.Units;

/// <summary>
/// Represents information used to update
/// an existing measurement unit.
/// </summary>
public class UpdateUnitDto
{
    /// <summary>
    /// Updated unit code.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Updated unit name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Updated symbol.
    /// </summary>
    public string? Symbol { get; set; }

    /// <summary>
    /// Indicates whether the unit remains active.
    /// </summary>
    public bool IsActive { get; set; }
}
