namespace backend.DTOs.Exchange;

/// <summary>Represents the agreement generated from an accepted proposal.</summary>
public class ExchangeAgreementDto
{
    public Guid Id { get; set; }
    public Guid ExchangeProposalId { get; set; }
    public string AgreementNumber { get; set; } = string.Empty;
    public DateOnly EffectiveDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public decimal ApprovedQuantity { get; set; }
    public decimal ApprovedPricePerUnit { get; set; }
    public decimal ContractValue { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}
