namespace backend.DTOs.Marketplace;
/// <summary>Represents data required to create a listing from owned inventory.</summary>
public class CreateMarketplaceListingDto
{
    public Guid WasteInventoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal AvailableQuantity { get; set; }
    public decimal PricePerUnit { get; set; }
    public decimal MinimumOrderQuantity { get; set; }
    public DateOnly PublishDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public bool PublishImmediately { get; set; }
}
