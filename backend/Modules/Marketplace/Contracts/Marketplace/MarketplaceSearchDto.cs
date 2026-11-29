namespace backend.DTOs.Marketplace;
/// <summary>Defines marketplace browsing filters and pagination.</summary>
public class MarketplaceSearchDto
{
    public string? SearchTerm { get; set; }
    public Guid? WasteTypeId { get; set; }
    public decimal? MinimumQuantity { get; set; }
    public decimal? MaximumPrice { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SortBy { get; set; }
    public bool SortDescending { get; set; }
}
