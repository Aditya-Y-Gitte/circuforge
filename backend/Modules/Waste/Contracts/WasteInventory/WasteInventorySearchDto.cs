namespace backend.DTOs.WasteInventory;
/// <summary>Defines filters for the authenticated industry's waste inventory.</summary>
public class WasteInventorySearchDto
{
    /// <summary>Gets or sets an optional plant filter.</summary>
    public Guid? PlantId { get; set; }
    /// <summary>Gets or sets an optional waste-type filter.</summary>
    public Guid? WasteTypeId { get; set; }
    /// <summary>Gets or sets an optional status filter.</summary>
    public string? Status { get; set; }
    /// <summary>Gets or sets an optional text search.</summary>
    public string? SearchTerm { get; set; }
    /// <summary>Gets or sets the one-based page number.</summary>
    public int PageNumber { get; set; } = 1;
    /// <summary>Gets or sets page size, from 1 through 100.</summary>
    public int PageSize { get; set; } = 20;
}
