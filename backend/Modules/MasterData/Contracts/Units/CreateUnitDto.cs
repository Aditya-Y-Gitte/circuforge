namespace backend.DTOs.Masters.Units;

/// <summary>
/// Represents the information required
/// to create a measurement unit.
/// </summary>
public class CreateUnitDto
{
    /// <summary>
    /// Internal unit code.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Unit name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Unit symbol.
    /// </summary>
    public string? Symbol { get; set; }
}
