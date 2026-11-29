namespace backend.DTOs.Exchange;

/// <summary>Represents an exchange proposal visible to its participants.</summary>
public class ExchangeProposalDto
{
    public Guid Id { get; set; }
    public Guid ExchangeMatchId { get; set; }
    public Guid SellerIndustryId { get; set; }
    public string SellerIndustryName { get; set; } = string.Empty;
    public Guid BuyerIndustryId { get; set; }
    public string BuyerIndustryName { get; set; } = string.Empty;
    public decimal ProposedQuantity { get; set; }
    public decimal ProposedPricePerUnit { get; set; }
    public decimal ProposedTotalAmount { get; set; }
    public DateOnly ProposedDeliveryDate { get; set; }
    public string PaymentTerms { get; set; } = string.Empty;
    public string TransportResponsibility { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateOnly ExpiryDate { get; set; }
    public Guid? AgreementId { get; set; }
    public string CurrentUserParty { get; set; } = string.Empty;
}
