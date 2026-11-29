namespace backend.DTOs.Marketplace;
/// <summary>Represents the result of a listing-status change.</summary>
public class ListingStatusResultDto
{
    public Guid ListingId { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
}
