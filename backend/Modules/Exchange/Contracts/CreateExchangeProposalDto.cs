namespace backend.DTOs.Exchange;

/// <summary>Defines commercial terms proposed for a persisted exchange match.</summary>
public class CreateExchangeProposalDto
{
    public decimal ProposedQuantity { get; set; }
    public decimal ProposedPricePerUnit { get; set; }
    public DateOnly ProposedDeliveryDate { get; set; }
    public string PaymentTerms { get; set; } = string.Empty;
    public string TransportResponsibility { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateOnly ExpiryDate { get; set; }
}
