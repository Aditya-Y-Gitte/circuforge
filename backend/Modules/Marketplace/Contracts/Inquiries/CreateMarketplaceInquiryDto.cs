namespace backend.DTOs.Inquiries;

/// <summary>Defines a buyer's inquiry about a marketplace listing.</summary>
public class CreateMarketplaceInquiryDto
{
    public string Message { get; set; } = string.Empty;
    public decimal RequestedQuantity { get; set; }
    public decimal? OfferedPricePerUnit { get; set; }
}
