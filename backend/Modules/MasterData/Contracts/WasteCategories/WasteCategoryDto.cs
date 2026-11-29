namespace backend.DTOs.Masters.WasteCategories;

/// <summary>
/// Represents a waste category used to group
/// similar waste types.
///
/// Examples:
/// - Plastic Waste
/// - Metal Waste
/// - Organic Waste
/// - Hazardous Waste
/// </summary>
public class WasteCategoryDto
{
    /// <summary>
    /// Unique identifier of the waste category.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Name of the waste category.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional description of the waste category.
    /// </summary>
    public string? Description { get; set; }
}
