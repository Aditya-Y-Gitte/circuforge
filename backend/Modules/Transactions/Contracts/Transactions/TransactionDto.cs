using backend.Enums;

namespace backend.DTOs.Transactions;

/// <summary>Represents an industry transaction summary.</summary>
public class TransactionDto
{
    public Guid Id { get; set; }
    public string TransactionNumber { get; set; } = string.Empty;
    public Guid ExchangeAgreementId { get; set; }
    public string AgreementNumber { get; set; } = string.Empty;
    public Guid SellerIndustryId { get; set; }
    public string SellerIndustryName { get; set; } = string.Empty;
    public Guid BuyerIndustryId { get; set; }
    public string BuyerIndustryName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal PricePerUnit { get; set; }
    public decimal TotalAmount { get; set; }
    public DateOnly DeliveryDate { get; set; }
    public TransactionStatus Status { get; set; }
    public DateOnly? CompletedDate { get; set; }
    public string CurrentUserParty { get; set; } = string.Empty;
}
