using backend.Models.Common;
using backend.Models.Waste;

namespace backend.Models.Masters;

/// <summary>
/// Represents specific waste materials.
///
/// Examples:
/// Blast Furnace Slag
/// Fly Ash
/// Mill Scale
/// Used Oil
/// Scrap Metal
/// </summary>
public class WasteType : BaseEntity
{
    /// <summary>
    /// Parent waste category.
    /// </summary>
    public Guid WasteCategoryId { get; set; }

    /// <summary>
    /// Parent category navigation.
    /// </summary>
    public WasteCategory WasteCategory { get; set; }
        = null!;

    /// <summary>
    /// Waste material name.
    /// </summary>
    public string Name { get; set; }
        = string.Empty;

    /// <summary>
    /// Detailed material description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Inventories of this waste type.
    /// </summary>
    public ICollection<WasteInventory> Inventories
    { get; set; } = new List<WasteInventory>();
}
