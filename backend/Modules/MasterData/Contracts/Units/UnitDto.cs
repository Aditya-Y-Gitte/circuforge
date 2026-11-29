namespace backend.DTOs.Masters.Units;

/// <summary>
/// Represents a measurement unit used
/// throughout the platform.
///
/// Examples:
/// - Kilogram (kg)
/// - Metric Ton (MT)
/// - Liter (L)
/// - Cubic Meter (m³)
/// </summary>
public class UnitDto
{
    /// <summary>
    /// Unique identifier of the unit.
    /// </summary>
    public Guid Id { get; set; }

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

    /// <summary>
    /// Indicates whether the unit is available
    /// for selection.
    /// </summary>
    public bool IsActive { get; set; }
}
