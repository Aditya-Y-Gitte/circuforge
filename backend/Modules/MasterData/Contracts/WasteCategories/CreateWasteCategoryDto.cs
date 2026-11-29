namespace backend.DTOs.Masters.WasteCategories;

/// <summary>
/// Represents the information required to create
/// a new waste category.
/// </summary>
public class CreateWasteCategoryDto
{
    /// <summary>
    /// Name of the waste category.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Detailed description of the category.
    /// </summary>
    public string? Description { get; set; }
}
