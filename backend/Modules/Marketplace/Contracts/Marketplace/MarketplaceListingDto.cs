namespace backend.DTOs.Marketplace;
/// <summary>Represents a marketplace listing summary.</summary>
public class MarketplaceListingDto
{
    public Guid Id { get; set; }
    public string ListingCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public Guid WasteInventoryId { get; set; }
    public Guid WasteTypeId { get; set; }
    public string WasteTypeName { get; set; } = string.Empty;
    public string WasteCategoryName { get; set; } = string.Empty;
    public decimal AvailableQuantity { get; set; }
    public Guid UnitId { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public string? UnitSymbol { get; set; }
    public decimal PricePerUnit { get; set; }
    public decimal MinimumOrderQuantity { get; set; }
    public Guid SellerIndustryId { get; set; }
    public string SellerIndustryName { get; set; } = string.Empty;
    public Guid PlantId { get; set; }
    public string PlantName { get; set; } = string.Empty;
    public string PlantAddress { get; set; } = string.Empty;
    public DateOnly PublishDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
}
