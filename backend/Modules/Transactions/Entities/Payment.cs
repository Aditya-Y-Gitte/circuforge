using backend.Models.Common;

namespace backend.Models.Transactions;

using backend.Enums;

/// <summary>
/// Payment made against a transaction.
///
/// Supports:
///
/// - Advance Payments
/// - Partial Payments
/// - Final Settlements
/// - Refunds
///
/// A transaction can have
/// multiple payment entries.
/// </summary>
public class Payment : AuditableEntity
{
    /// <summary>
    /// Related transaction.
    /// </summary>
    public Guid TransactionId { get; set; }

    /// <summary>
    /// Transaction navigation.
    /// </summary>
    public Transaction Transaction { get; set; }
        = null!;

    /// <summary>
    /// Payment reference.
    ///
    /// Example:
    /// UTR123456789
    /// </summary>
    public string PaymentReference { get; set; }
        = string.Empty;

    /// <summary>
    /// Amount paid.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Payment date.
    /// </summary>
    public DateTime PaymentDate { get; set; }

    /// <summary>
    /// Payment method.
    ///
    /// BankTransfer
    /// RTGS
    /// NEFT
    /// UPI
    /// Cheque
    /// </summary>
    public string PaymentMethod { get; set; }
        = string.Empty;

    /// <summary>
    /// Payment type.
    ///
    /// Advance
    /// Partial
    /// Final
    /// Refund
    /// </summary>
    public string PaymentType { get; set; }
        = string.Empty;

    /// <summary>
    /// Payment status.
    ///
    /// Pending
    /// Processing
    /// Paid
    /// Failed
    /// Refunded
    /// </summary>
    public PaymentStatus Status { get; set; }
    = PaymentStatus.Pending;

    /// <summary>
    /// Additional comments.
    /// </summary>
    public string? Remarks { get; set; }
}
