using backend.Models.Common;
using backend.Models.Industries;

namespace backend.Models.Compliance;

/// <summary>
/// Regulatory filing submitted by
/// an industry to a government authority.
///
/// Examples:
///
/// Quarterly Compliance Return
/// Annual Environmental Statement
/// Hazardous Waste Return
/// Water Consumption Report
/// ESG Report
///
/// Submissions undergo review
/// by government authorities.
/// </summary>
public class ComplianceSubmission : AuditableEntity
{
    /// <summary>
    /// Submitting industry.
    /// </summary>
    public Guid IndustryId { get; set; }

    /// <summary>
    /// Industry navigation.
    /// </summary>
    public Industry Industry { get; set; }
        = null!;

    /// <summary>
    /// Submission reference.
    ///
    /// Example:
    /// SUB-2026-00451
    /// </summary>
    public string SubmissionNumber { get; set; }
        = string.Empty;

    /// <summary>
    /// Submission title.
    /// </summary>
    public string SubmissionTitle { get; set; }
        = string.Empty;

    /// <summary>
    /// Submission category.
    ///
    /// Environmental
    /// WasteManagement
    /// ESG
    /// Safety
    /// WaterUsage
    /// CarbonReporting
    /// </summary>
    public string SubmissionType { get; set; }
        = string.Empty;

    /// <summary>
    /// Reporting period start.
    /// </summary>
    public DateOnly ReportingPeriodStart { get; set; }

    /// <summary>
    /// Reporting period end.
    /// </summary>
    public DateOnly ReportingPeriodEnd { get; set; }

    /// <summary>
    /// Files submitted to authority.
    /// </summary>
    public string FileUrl { get; set; }
        = string.Empty;

    /// <summary>
    /// Submission date.
    /// </summary>
    public DateTime SubmittedAt { get; set; }

    /// <summary>
    /// Government review status.
    ///
    /// Draft
    /// Submitted
    /// UnderReview
    /// Approved
    /// Rejected
    /// ReturnedForCorrection
    /// </summary>
    public string Status { get; set; }
        = "Draft";

    /// <summary>
    /// Additional comments.
    /// </summary>
    public string? Remarks { get; set; }

    /// <summary>
    /// Reviews performed on this submission.
    /// </summary>
    public ICollection<ComplianceReview> Reviews
    { get; set; } = new List<ComplianceReview>();
}
