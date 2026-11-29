using backend.Models.Common;

namespace backend.Models.Transactions;

/// <summary>
/// Documents associated with transactions.
///
/// Examples:
///
/// - Commercial Invoice
/// - Tax Invoice
/// - E-Way Bill
/// - Exchange Agreement
/// - Delivery Challan
/// - Transport Receipt
/// - Material Acceptance Note
/// - Quality Certificate
///
/// These documents support:
///
/// - Compliance
/// - Audits
/// - Payments
/// - Government Monitoring
/// </summary>
public class TransactionDocument : AuditableEntity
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
    /// Document unique reference.
    ///
    /// Example:
    /// DOC-2026-08945
    /// </summary>
    public string DocumentNumber { get; set; }
        = string.Empty;

    /// <summary>
    /// User-friendly document title.
    /// </summary>
    public string DocumentName { get; set; }
        = string.Empty;

    /// <summary>
    /// Document category.
    ///
    /// Invoice
    /// Agreement
    /// Logistics
    /// Compliance
    /// Certificate
    /// Delivery
    /// </summary>
    public string DocumentType { get; set; }
        = string.Empty;

    /// <summary>
    /// Physical file storage path.
    /// </summary>
    public string FileUrl { get; set; }
        = string.Empty;

    /// <summary>
    /// File format.
    ///
    /// PDF
    /// JPG
    /// PNG
    /// DOCX
    /// XLSX
    /// </summary>
    public string FileType { get; set; }
        = string.Empty;

    /// <summary>
    /// File size in bytes.
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// Issue date of document.
    /// </summary>
    public DateOnly? IssueDate { get; set; }

    /// <summary>
    /// Expiration date if applicable.
    /// </summary>
    public DateOnly? ExpiryDate { get; set; }

    /// <summary>
    /// Current document status.
    ///
    /// Draft
    /// Uploaded
    /// Approved
    /// Rejected
    /// Expired
    /// </summary>
    public string Status { get; set; }
        = "Uploaded";

    /// <summary>
    /// Additional remarks.
    /// </summary>
    public string? Remarks { get; set; }
}
