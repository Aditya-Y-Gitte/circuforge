namespace backend.DTOs.Marketplace;
/// <summary>Represents editable fields of an owned marketplace listing.</summary>
public class UpdateMarketplaceListingDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal AvailableQuantity { get; set; }
    public decimal PricePerUnit { get; set; }
    public decimal MinimumOrderQuantity { get; set; }
    public DateOnly ExpiryDate { get; set; }
}
