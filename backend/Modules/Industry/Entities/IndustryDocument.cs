using backend.Models.Common;

namespace backend.Models.Industries;

/// <summary>
/// Company-level uploaded document.
///
/// Examples:
/// - GST Certificate
/// - Corporate Registration
/// - Pollution Control License
/// - Sustainability Report
/// - Consent to Operate
/// </summary>
public class IndustryDocument : AuditableEntity
{
    /// <summary>
    /// Parent Industry.
    /// </summary>
    public Guid IndustryId { get; set; }

    /// <summary>
    /// Industry navigation.
    /// </summary>
    public Industry Industry { get; set; }
        = null!;

    /// <summary>
    /// Document title.
    /// </summary>
    public string DocumentName { get; set; }
        = string.Empty;

    /// <summary>
    /// Document classification.
    ///
    /// Registration
    /// Compliance
    /// Certificate
    /// Sustainability
    /// Financial
    /// </summary>
    public string DocumentType { get; set; }
        = string.Empty;

    /// <summary>
    /// Physical file location.
    /// </summary>
    public string FileUrl { get; set; }
        = string.Empty;

    /// <summary>
    /// File extension.
    ///
    /// PDF
    /// JPG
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
    /// Optional expiration date.
    /// </summary>
    public DateOnly? ExpiryDate { get; set; }

    /// <summary>
    /// Document status.
    ///
    /// Valid
    /// Expired
    /// Pending Review
    /// </summary>
    public string Status { get; set; }
        = "Valid";
}
