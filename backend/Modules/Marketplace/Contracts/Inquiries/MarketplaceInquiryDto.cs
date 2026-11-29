namespace backend.DTOs.Inquiries;

/// <summary>Represents marketplace inquiry details visible to its participants.</summary>
public class MarketplaceInquiryDto
{
    public Guid Id { get; set; }
    public Guid MarketplaceListingId { get; set; }
    public Guid UserId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public decimal RequestedQuantity { get; set; }
    public decimal? OfferedPricePerUnit { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime InquiryDate { get; set; }
}
