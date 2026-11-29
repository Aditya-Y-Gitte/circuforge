using backend.Models.Common;
using backend.Models.Exchange;
using backend.Models.Industries;
using backend.Enums;

namespace backend.Models.Transactions;

/// <summary>
/// Represents the actual business transaction
/// executed between a buyer and seller.
///
/// Transactions are created after an
/// Exchange Agreement has been approved.
///
/// This is one of the most important
/// entities in the platform as it drives:
///
/// - Revenue
/// - Waste Diversion Metrics
/// - Circularity KPIs
/// - Sustainability Reports
/// - Government Monitoring
///
/// Workflow:
///
/// Marketplace Listing
///      ↓
/// Exchange Match
///      ↓
/// Proposal
///      ↓
/// Agreement
///      ↓
/// Transaction
///      ↓
/// Shipment
///      ↓
/// Delivery
///      ↓
/// Completion
/// </summary>
public class Transaction : AuditableEntity
{
    /// <summary>
    /// Parent agreement.
    /// </summary>
    public Guid ExchangeAgreementId { get; set; }

    /// <summary>
    /// Agreement navigation.
    /// </summary>
    public ExchangeAgreement ExchangeAgreement { get; set; }
        = null!;

    /// <summary>
    /// Transaction number.
    ///
    /// Example:
    /// TXN-2026-001245
    /// </summary>
    public string TransactionNumber { get; set; }
        = string.Empty;

    /// <summary>
    /// Seller organization.
    /// </summary>
    public Guid SellerIndustryId { get; set; }

    /// <summary>
    /// Seller navigation.
    /// </summary>
    public Industry SellerIndustry { get; set; }
        = null!;

    /// <summary>
    /// Buyer organization.
    /// </summary>
    public Guid BuyerIndustryId { get; set; }

    /// <summary>
    /// Buyer navigation.
    /// </summary>
    public Industry BuyerIndustry { get; set; }
        = null!;

    /// <summary>
    /// Quantity involved in transaction.
    /// </summary>
    public decimal Quantity { get; set; }

    /// <summary>
    /// Indicates that this transaction reserved inventory and listing quantity.
    /// </summary>
    public bool InventoryReserved { get; set; }

    /// <summary>
    /// Unit price.
    /// </summary>
    public decimal PricePerUnit { get; set; }

    /// <summary>
    /// Total transaction value.
    ///
    /// Quantity × PricePerUnit
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Delivery due date.
    /// </summary>
    public DateOnly DeliveryDate { get; set; }

    /// <summary>
    /// Payment conditions.
    ///
    /// Advance
    /// Net15
    /// Net30
    /// PaymentOnDelivery
    /// </summary>
    public string PaymentTerms { get; set; }
        = string.Empty;

    /// <summary>
    /// Transport ownership.
    ///
    /// BuyerArranged
    /// SellerArranged
    /// ThirdPartyLogistics
    /// </summary>
    public string TransportResponsibility { get; set; }
        = string.Empty;

    /// <summary>
    /// Current transaction status.
    ///
    /// Created
    /// Confirmed
    /// Dispatched
    /// InTransit
    /// Delivered
    /// Completed
    /// Cancelled
    /// </summary>
    public TransactionStatus Status { get; set; }
    = TransactionStatus.Created;

    /// <summary>
    /// Actual completion date.
    /// </summary>
    public DateOnly? CompletedDate { get; set; }

    /// <summary>
    /// Free-form remarks.
    /// </summary>
    public string? Remarks { get; set; }

    /// <summary>
    /// Transaction payments.
    /// </summary>
    public ICollection<Payment> Payments
    { get; set; } = new List<Payment>();

    /// <summary>
    /// Shipment records.
    /// </summary>
    public ICollection<Shipment> Shipments
    { get; set; } = new List<Shipment>();

    /// <summary>
    /// Transaction documents.
    /// </summary>
    public ICollection<TransactionDocument> Documents
    { get; set; } = new List<TransactionDocument>();

    /// <summary>
    /// PostgreSQL transaction identifier used for optimistic concurrency.
    /// </summary>
    public uint Version { get; private set; }
}
