using backend.Models.Common;
using backend.Models.Industries;
using backend.Models.Masters;
using backend.Models.Marketplace;

namespace backend.Models.Waste;

/// <summary>
/// Represents available waste inventory generated
/// by an Industry Plant.
///
/// This is the core operational entity of the platform.
///
/// Every marketplace listing, exchange recommendation,
/// sustainability metric and circular transaction
/// originates from Waste Inventory.
///
/// Example:
///
/// Blast Furnace Slag
/// Generated = 1000 T
/// Reserved = 250 T
/// Available = 750 T
/// </summary>
public class WasteInventory : AuditableEntity
{
    /// <summary>
    /// Source plant generating the waste.
    /// </summary>
    public Guid PlantId { get; set; }

    /// <summary>
    /// Plant navigation.
    /// </summary>
    public Plant Plant { get; set; } = null!;

    /// <summary>
    /// Waste material type.
    /// </summary>
    public Guid WasteTypeId { get; set; }

    /// <summary>
    /// Waste type navigation.
    /// </summary>
    public WasteType WasteType { get; set; } = null!;

    /// <summary>
    /// Unit of measurement.
    ///
    /// Examples:
    /// T
    /// Kg
    /// KL
    /// Units
    /// </summary>
    public Guid UnitId { get; set; }

    /// <summary>
    /// Unit navigation.
    /// </summary>
    public Unit Unit { get; set; } = null!;

    /// <summary>
    /// Total quantity generated.
    /// </summary>
    public decimal Quantity { get; set; }

    /// <summary>
    /// Quantity currently reserved by
    /// active transactions or proposals.
    /// </summary>
    public decimal ReservedQuantity { get; set; }

    /// <summary>
    /// Quantity available for listing.
    ///
    /// Business Logic:
    ///
    /// Quantity - ReservedQuantity
    /// </summary>
    public decimal AvailableQuantity { get; set; }

    /// <summary>
    /// Marketplace selling price per unit.
    /// </summary>
    public decimal PricePerUnit { get; set; }

    /// <summary>
    /// Inventory availability date.
    /// </summary>
    public DateOnly AvailableFrom { get; set; }

    /// <summary>
    /// Waste classification.
    ///
    /// Non-Hazardous
    /// Hazardous
    /// Recyclable
    /// Reusable By-Product
    /// </summary>
    public string Classification { get; set; }
        = string.Empty;

    /// <summary>
    /// Internal stock keeping code.
    ///
    /// Example:
    /// INV-2026-000145
    /// </summary>
    public string InventoryCode { get; set; }
        = string.Empty;

    /// <summary>
    /// Current inventory status.
    ///
    /// Available
    /// Reserved
    /// LowStock
    /// OutOfStock
    /// Archived
    /// </summary>
    public string Status { get; set; }
        = WasteInventoryStatuses.Available;

    /// <summary>
    /// Additional operational notes.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Estimated storage area or yard location.
    /// </summary>
    public string? StorageLocation { get; set; }

    /// <summary>
    /// Material passport information.
    /// </summary>
    public MaterialPassport? MaterialPassport { get; set; }

    /// <summary>
    /// Quality and laboratory certificates.
    /// </summary>
    public ICollection<WasteCertificate> Certificates
    { get; set; } = new List<WasteCertificate>();

    /// <summary>
    /// Published marketplace listings.
    /// </summary>
    public ICollection<MarketplaceListing> MarketplaceListings
    { get; set; } = new List<MarketplaceListing>();

    /// <summary>
    /// PostgreSQL transaction identifier used for optimistic concurrency.
    /// </summary>
    public uint Version { get; private set; }
}
