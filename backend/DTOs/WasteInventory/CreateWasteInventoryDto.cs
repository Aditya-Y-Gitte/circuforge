using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.WasteInventory;

/// <summary>
/// DTO used to create a new waste inventory record.
/// </summary>
public class CreateWasteInventoryDto
{
    /// <summary>
    /// Plant owning the inventory.
    /// </summary>
    [Required]
    public Guid PlantId { get; set; }

    /// <summary>
    /// Waste type being stored.
    /// </summary>
    [Required]
    public Guid WasteTypeId { get; set; }

    /// <summary>
    /// Unit of measurement.
    /// </summary>
    [Required]
    public Guid UnitId { get; set; }

    /// <summary>
    /// Total generated waste quantity.
    /// </summary>
    [Range(0.01, double.MaxValue)]
    public decimal Quantity { get; set; }

    /// <summary>
    /// Quantity reserved for transactions.
    /// </summary>
    [Range(0, double.MaxValue)]
    public decimal ReservedQuantity { get; set; }

    /// <summary>
    /// Available quantity for sale or exchange.
    /// </summary>
    [Range(0, double.MaxValue)]
    public decimal AvailableQuantity { get; set; }

    /// <summary>
    /// Price per unit.
    /// </summary>
    [Range(0, double.MaxValue)]
    public decimal PricePerUnit { get; set; }

    /// <summary>
    /// Date from which waste becomes available.
    /// </summary>
    [Required]
    public DateOnly AvailableFrom { get; set; }

    /// <summary>
    /// Waste classification.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Classification { get; set; } = string.Empty;

    /// <summary>
    /// Unique inventory code.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string InventoryCode { get; set; } = string.Empty;

    /// <summary>
    /// Current inventory status.
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Additional notes about inventory.
    /// </summary>
    [MaxLength(2000)]
    public string? Description { get; set; }

    /// <summary>
    /// Storage location within the facility.
    /// </summary>
    [MaxLength(500)]
    public string? StorageLocation { get; set; }
}