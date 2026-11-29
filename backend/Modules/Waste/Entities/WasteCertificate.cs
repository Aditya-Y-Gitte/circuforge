using backend.Models.Common;

namespace backend.Models.Waste;

/// <summary>
/// Quality assurance or compliance certificate
/// associated with a waste inventory item.
///
/// Used to establish trust with:
///
/// - Potential Buyers
/// - Government Authorities
/// - Auditors
/// - Compliance Teams
///
/// Examples:
///
/// Chemical Composition Report
/// Safety Data Sheet (SDS)
/// Metal Purity Report
/// Laboratory Analysis Report
/// </summary>
public class WasteCertificate : AuditableEntity
{
    /// <summary>
    /// Related inventory.
    /// </summary>
    public Guid WasteInventoryId { get; set; }

    /// <summary>
    /// Inventory navigation.
    /// </summary>
    public WasteInventory WasteInventory { get; set; }
        = null!;

    /// <summary>
    /// Certificate title.
    ///
    /// Example:
    /// Chemical Composition Report
    /// </summary>
    public string CertificateName { get; set; }
        = string.Empty;

    /// <summary>
    /// Certificate number.
    ///
    /// Example:
    /// LAB-2026-00482
    /// </summary>
    public string CertificateNumber { get; set; }
        = string.Empty;

    /// <summary>
    /// Certificate type.
    ///
    /// Lab Report
    /// SDS
    /// Purity Certificate
    /// Environmental Clearance
    /// </summary>
    public string CertificateType { get; set; }
        = string.Empty;

    /// <summary>
    /// Testing laboratory.
    /// </summary>
    public string LaboratoryName { get; set; }
        = string.Empty;

    /// <summary>
    /// Issue date.
    /// </summary>
    public DateOnly IssueDate { get; set; }

    /// <summary>
    /// Expiry date.
    /// </summary>
    public DateOnly? ExpiryDate { get; set; }

    /// <summary>
    /// Certificate document storage URL.
    /// </summary>
    public string FileUrl { get; set; }
        = string.Empty;

    /// <summary>
    /// Uploaded file format.
    ///
    /// PDF
    /// JPG
    /// PNG
    /// DOCX
    /// </summary>
    public string FileType { get; set; }
        = string.Empty;

    /// <summary>
    /// Current certificate status.
    ///
    /// Valid
    /// Expired
    /// Pending Review
    /// Revoked
    /// </summary>
    public string Status { get; set; }
        = "Valid";

    /// <summary>
    /// Indicates whether buyers
    /// can view this certificate.
    /// </summary>
    public bool IsBuyerVisible { get; set; }
        = true;

    /// <summary>
    /// Notes from compliance team.
    /// </summary>
    public string? Remarks { get; set; }
}
