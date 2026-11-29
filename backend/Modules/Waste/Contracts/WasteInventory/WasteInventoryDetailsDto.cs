namespace backend.DTOs.WasteInventory;

/// <summary>
/// Detailed waste inventory information including
/// related plant, waste type, and unit details.
/// Used for inventory detail pages and marketplace views.
/// </summary>
public class WasteInventoryDetailsDto
{
    /// <summary>
    /// Unique inventory identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Plant identifier.
    /// </summary>
    public Guid PlantId { get; set; }

    /// <summary>
    /// Plant name.
    /// </summary>
    public string PlantName { get; set; } = string.Empty;

    /// <summary>
    /// Waste type identifier.
    /// </summary>
    public Guid WasteTypeId { get; set; }

    /// <summary>
    /// Waste type name.
    /// </summary>
    public string WasteTypeName { get; set; } = string.Empty;

    /// <summary>
    /// Waste category name.
    /// </summary>
    public string WasteCategoryName { get; set; } = string.Empty;

    /// <summary>
    /// Measurement unit identifier.
    /// </summary>
    public Guid UnitId { get; set; }

    /// <summary>
    /// Measurement unit name.
    /// </summary>
    public string UnitName { get; set; } = string.Empty;

    /// <summary>
    /// Measurement symbol.
    /// Example: kg, ton, L.
    /// </summary>
    public string? UnitSymbol { get; set; }

    /// <summary>
    /// Total quantity.
    /// </summary>
    public decimal Quantity { get; set; }

    /// <summary>
    /// Reserved quantity.
    /// </summary>
    public decimal ReservedQuantity { get; set; }

    /// <summary>
    /// Available quantity.
    /// </summary>
    public decimal AvailableQuantity { get; set; }

    /// <summary>
    /// Price per unit.
    /// </summary>
    public decimal PricePerUnit { get; set; }

    /// <summary>
    /// Availability start date.
    /// </summary>
    public DateOnly AvailableFrom { get; set; }

    /// <summary>
    /// Waste classification.
    /// </summary>
    public string Classification { get; set; } = string.Empty;

    /// <summary>
    /// Inventory reference code.
    /// </summary>
    public string InventoryCode { get; set; } = string.Empty;

    /// <summary>
    /// Inventory status.
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Inventory description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Storage location details.
    /// </summary>
    public string? StorageLocation { get; set; }

    /// <summary>
    /// Indicates whether a material passport exists.
    /// </summary>
    public bool HasMaterialPassport { get; set; }

    /// <summary>
    /// Number of waste certificates attached.
    /// </summary>
    public int CertificateCount { get; set; }

    /// <summary>
    /// Number of marketplace listings created from this inventory.
    /// </summary>
    public int ListingCount { get; set; }
}
