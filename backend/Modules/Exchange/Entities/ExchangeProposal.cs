using backend.Models.Common;
using backend.Models.Industries;

namespace backend.Models.Exchange;

/// <summary>
/// Commercial proposal created between
/// buyer and seller.
///
/// Example Workflow:
///
/// Marketplace Listing
///      ↓
/// Exchange Match
///      ↓
/// Proposal
///      ↓
/// Accepted / Rejected
///
/// Accepted proposals create
/// Exchange Agreements.
/// </summary>
public class ExchangeProposal : AuditableEntity
{
    /// <summary>
    /// Associated exchange match.
    /// </summary>
    public Guid ExchangeMatchId { get; set; }

    /// <summary>
    /// Match navigation.
    /// </summary>
    public ExchangeMatch ExchangeMatch { get; set; }
        = null!;

    /// <summary>
    /// Seller industry.
    /// </summary>
    public Guid SellerIndustryId { get; set; }

    /// <summary>
    /// Seller navigation.
    /// </summary>
    public Industry SellerIndustry { get; set; }
        = null!;

    /// <summary>
    /// Buyer industry.
    /// </summary>
    public Guid BuyerIndustryId { get; set; }

    /// <summary>
    /// Buyer navigation.
    /// </summary>
    public Industry BuyerIndustry { get; set; }
        = null!;

    /// <summary>
    /// Proposed quantity.
    /// </summary>
    public decimal ProposedQuantity { get; set; }

    /// <summary>
    /// Proposed unit price.
    /// </summary>
    public decimal ProposedPricePerUnit { get; set; }

    /// <summary>
    /// Total proposal value.
    ///
    /// Calculated:
    ///
    /// Quantity × Unit Price
    /// </summary>
    public decimal ProposedTotalAmount { get; set; }

    /// <summary>
    /// Planned delivery date.
    /// </summary>
    public DateOnly ProposedDeliveryDate { get; set; }

    /// <summary>
    /// Payment conditions.
    ///
    /// Examples:
    /// Advance Payment
    /// Net 15
    /// Net 30
    /// Payment On Delivery
    /// </summary>
    public string PaymentTerms { get; set; }
        = string.Empty;

    /// <summary>
    /// Logistics responsibility.
    ///
    /// Buyer Arranged
    /// Seller Arranged
    /// Third Party Logistics
    /// </summary>
    public string TransportResponsibility { get; set; }
        = string.Empty;

    /// <summary>
    /// Additional proposal remarks.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Current proposal status.
    ///
    /// Draft
    /// Pending
    /// Accepted
    /// Rejected
    /// Withdrawn
    /// Expired
    /// </summary>
    public string Status { get; set; }
        = "Pending";

    /// <summary>
    /// Proposal expiration date.
    /// </summary>
    public DateOnly ExpiryDate { get; set; }

    /// <summary>
    /// Related agreement.
    /// </summary>
    public ExchangeAgreement? Agreement { get; set; }
}
