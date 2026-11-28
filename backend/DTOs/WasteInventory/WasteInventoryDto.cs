namespace backend.DTOs.WasteInventory;
/// <summary>Represents a waste inventory item owned by the authenticated industry.</summary>
public class WasteInventoryDto
{
    public Guid Id { get; set; }
    public Guid PlantId { get; set; }
    public string PlantName { get; set; } = string.Empty;
    public Guid WasteTypeId { get; set; }
    public string WasteTypeName { get; set; } = string.Empty;
    public string WasteCategoryName { get; set; } = string.Empty;
    public Guid UnitId { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public string? UnitSymbol { get; set; }
    public decimal Quantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal PricePerUnit { get; set; }
    public DateOnly AvailableFrom { get; set; }
    public string Classification { get; set; } = string.Empty;
    public string InventoryCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? StorageLocation { get; set; }
}
