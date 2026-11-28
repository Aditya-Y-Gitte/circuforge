namespace backend.DTOs.Marketplace;
/// <summary>Represents a request to change an owned listing's lifecycle status.</summary>
public class ChangeMarketplaceListingStatusDto
{
    public string Status { get; set; } = string.Empty;
    public string? Reason { get; set; }
}
