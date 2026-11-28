namespace backend.DTOs.Common;

/// <summary>
/// Lightweight DTO used to populate
/// dropdowns and lookup controls in the UI.
///
/// Commonly used for:
/// - Sectors
/// - Industries
/// - Plants
/// - Waste Categories
/// - Waste Types
/// - Units
/// - Locations
/// </summary>
public class DropdownDto
{
    /// <summary>
    /// Unique identifier of the dropdown item.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Display text presented to the user.
    /// </summary>
    public string Name { get; set; } = string.Empty;
}