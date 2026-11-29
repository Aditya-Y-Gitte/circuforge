namespace backend.DTOs.Masters.WasteTypes;

/// <summary>
/// Represents the information required to create
/// a new waste type.
/// </summary>
public class CreateWasteTypeDto
{
    /// <summary>
    /// Parent waste category identifier.
    /// </summary>
    public Guid WasteCategoryId { get; set; }

    /// <summary>
    /// Waste type name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Detailed description.
    /// </summary>
    public string? Description { get; set; }
}
