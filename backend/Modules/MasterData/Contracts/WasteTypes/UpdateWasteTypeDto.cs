namespace backend.DTOs.Masters.WasteTypes;

/// <summary>
/// Represents information used to update
/// an existing waste type.
/// </summary>
public class UpdateWasteTypeDto
{
    /// <summary>
    /// Parent waste category identifier.
    /// </summary>
    public Guid WasteCategoryId { get; set; }

    /// <summary>
    /// Updated waste type name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Updated description.
    /// </summary>
    public string? Description { get; set; }
}
