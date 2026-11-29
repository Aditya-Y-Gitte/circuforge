namespace backend.DTOs.Masters.WasteTypes;

/// <summary>
/// Represents a specific waste type within
/// a waste category.
///
/// Example:
/// Category: Plastic Waste
/// Waste Type: PET Bottles
/// </summary>
public class WasteTypeDto
{
    /// <summary>
    /// Unique identifier of the waste type.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Parent waste category identifier.
    /// </summary>
    public Guid WasteCategoryId { get; set; }

    /// <summary>
    /// Name of the waste type.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional description.
    /// </summary>
    public string? Description { get; set; }
}
