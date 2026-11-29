using backend.Models.Common;

namespace backend.Models.Masters;

/// <summary>
/// Top-level waste classification.
///
/// Used for reporting, filtering,
/// compliance and matching.
/// </summary>
public class WasteCategory : BaseEntity
{
    /// <summary>
    /// Category Name.
    ///
    /// Examples:
    /// Metal Waste
    /// Mineral Waste
    /// Hazardous Waste
    /// Organic Waste
    /// </summary>
    public string Name { get; set; }
        = string.Empty;

    /// <summary>
    /// Category description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Waste types under this category.
    /// </summary>
    public ICollection<WasteType> WasteTypes
    { get; set; } = new List<WasteType>();
}
