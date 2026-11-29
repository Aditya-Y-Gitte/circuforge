namespace backend.DTOs.Masters.WasteCategories;

/// <summary>
/// Represents updated information for an
/// existing waste category.
/// </summary>
public class UpdateWasteCategoryDto
{
    /// <summary>
    /// Updated category name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Updated description.
    /// </summary>
    public string? Description { get; set; }
}
