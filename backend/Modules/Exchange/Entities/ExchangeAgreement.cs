using backend.Models.Common;
using backend.Models.Transactions;

namespace backend.Models.Exchange;

/// <summary>
/// Formal commercial agreement created
/// after proposal acceptance.
///
/// Agreement represents a commitment
/// between two organizations.
///
/// Workflow:
///
/// Exchange Match
///      ↓
/// Proposal
///      ↓
/// Agreement
///      ↓
/// Transaction
///
/// A completed agreement can generate
/// one or more transactions.
/// </summary>
public class ExchangeAgreement : AuditableEntity
{
    /// <summary>
    /// Accepted proposal.
    /// </summary>
    public Guid ExchangeProposalId { get; set; }

    /// <summary>
    /// Proposal navigation.
    /// </summary>
    public ExchangeProposal ExchangeProposal
    { get; set; } = null!;

    /// <summary>
    /// Agreement number.
    ///
    /// Example:
    /// AGR-2026-000089
    /// </summary>
    public string AgreementNumber { get; set; }
        = string.Empty;

    /// <summary>
    /// Date agreement became effective.
    /// </summary>
    public DateOnly EffectiveDate { get; set; }

    /// <summary>
    /// Agreement expiry date.
    /// </summary>
    public DateOnly? ExpiryDate { get; set; }

    /// <summary>
    /// Approved quantity.
    /// </summary>
    public decimal ApprovedQuantity { get; set; }

    /// <summary>
    /// Approved unit price.
    /// </summary>
    public decimal ApprovedPricePerUnit { get; set; }

    /// <summary>
    /// Approved contract value.
    /// </summary>
    public decimal ContractValue { get; set; }

    /// <summary>
    /// Signed agreement document.
    /// </summary>
    public string? AgreementDocumentUrl { get; set; }

    /// <summary>
    /// Agreement status.
    ///
    /// Pending Signature
    /// Active
    /// Fulfilled
    /// Terminated
    /// Expired
    /// </summary>
    public string Status { get; set; }
        = "Active";

    /// <summary>
    /// Additional contractual notes.
    /// </summary>
    public string? Remarks { get; set; }

    /// <summary>
    /// Transactions generated
    /// under this agreement.
    /// </summary>
    public ICollection<Transaction> Transactions
    { get; set; } = new List<Transaction>();
}
