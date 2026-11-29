using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.WasteInventory;

/// <summary>
/// DTO used to update an existing waste inventory record.
/// </summary>
public class UpdateWasteInventoryDto
{
    /// <summary>
    /// Total waste quantity.
    /// </summary>
    [Range(0.01, double.MaxValue)]
    public decimal Quantity { get; set; }

    /// <summary>
    /// Reserved quantity.
    /// </summary>
    [Range(0, double.MaxValue)]
    public decimal ReservedQuantity { get; set; }

    /// <summary>
    /// Available quantity.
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
    public DateOnly AvailableFrom { get; set; }

    /// <summary>
    /// Waste classification.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Classification { get; set; } = string.Empty;

    /// <summary>
    /// Current inventory status.
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Inventory description.
    /// </summary>
    [MaxLength(2000)]
    public string? Description { get; set; }

    /// <summary>
    /// Storage location information.
    /// </summary>
    [MaxLength(500)]
    public string? StorageLocation { get; set; }
}
