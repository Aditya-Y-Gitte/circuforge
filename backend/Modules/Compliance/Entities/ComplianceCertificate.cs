using backend.Models.Common;
using backend.Models.Industries;

namespace backend.Models.Compliance;

/// <summary>
/// Regulatory, statutory or environmental certificate
/// issued to an Industry.
///
/// Used for:
///
/// - Regulatory Compliance
/// - Environmental Approvals
/// - Government Monitoring
/// - Audit Verification
///
/// Examples:
///
/// Consent To Operate
/// Consent To Establish
/// Hazardous Waste Authorization
/// ISO 14001
/// Environmental Clearance
/// Factory License
/// Pollution Control Board Approval
/// </summary>
public class ComplianceCertificate : AuditableEntity
{
    /// <summary>
    /// Industry owning the certificate.
    /// </summary>
    public Guid IndustryId { get; set; }

    /// <summary>
    /// Industry navigation.
    /// </summary>
    public Industry Industry { get; set; }
        = null!;

    /// <summary>
    /// Certificate number.
    /// </summary>
    public string CertificateNumber { get; set; }
        = string.Empty;

    /// <summary>
    /// Certificate title.
    /// </summary>
    public string CertificateName { get; set; }
        = string.Empty;

    /// <summary>
    /// Issuing authority.
    ///
    /// Example:
    /// Maharashtra Pollution Control Board
    /// Central Pollution Control Board
    /// ISO Certification Authority
    /// </summary>
    public string IssuingAuthority { get; set; }
        = string.Empty;

    /// <summary>
    /// Certificate category.
    ///
    /// Environmental
    /// Operational
    /// Quality
    /// WasteManagement
    /// Safety
    /// </summary>
    public string CertificateType { get; set; }
        = string.Empty;

    /// <summary>
    /// Certificate issue date.
    /// </summary>
    public DateOnly IssueDate { get; set; }

    /// <summary>
    /// Certificate validity end date.
    /// </summary>
    public DateOnly ExpiryDate { get; set; }

    /// <summary>
    /// Certificate document location.
    /// </summary>
    public string FileUrl { get; set; }
        = string.Empty;

    /// <summary>
    /// Document format.
    ///
    /// PDF
    /// JPG
    /// PNG
    /// DOCX
    /// </summary>
    public string FileType { get; set; }
        = string.Empty;

    /// <summary>
    /// Current validity status.
    ///
    /// Valid
    /// ExpiringSoon
    /// Expired
    /// Suspended
    /// Revoked
    /// </summary>
    public string Status { get; set; }
        = "Valid";

    /// <summary>
    /// Renewal reminder period in days.
    /// </summary>
    public int RenewalReminderDays { get; set; }
        = 30;

    /// <summary>
    /// Remarks from compliance team.
    /// </summary>
    public string? Remarks { get; set; }
}
