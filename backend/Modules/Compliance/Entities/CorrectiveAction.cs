using backend.Models.Common;

namespace backend.Models.Compliance;

/// <summary>
/// Corrective action issued by
/// a reviewing authority.
///
/// Created when non-compliance,
/// violations or deficiencies
/// are detected.
///
/// Examples:
///
/// Missing Waste Records
/// Expired Certificate
/// Incorrect Emission Reporting
/// Late Submission
///
/// Corrective actions must be resolved
/// before compliance closure.
/// </summary>
public class CorrectiveAction : AuditableEntity
{
    /// <summary>
    /// Parent review.
    /// </summary>
    public Guid ComplianceReviewId { get; set; }

    /// <summary>
    /// Review navigation.
    /// </summary>
    public ComplianceReview ComplianceReview
    { get; set; } = null!;

    /// <summary>
    /// Corrective action identifier.
    ///
    /// Example:
    /// CA-2026-000089
    /// </summary>
    public string ActionNumber { get; set; }
        = string.Empty;

    /// <summary>
    /// Corrective action title.
    /// </summary>
    public string Title { get; set; }
        = string.Empty;

    /// <summary>
    /// Detailed corrective action description.
    /// </summary>
    public string Description { get; set; }
        = string.Empty;

    /// <summary>
    /// Due date for resolution.
    /// </summary>
    public DateOnly DueDate { get; set; }

    /// <summary>
    /// Resolution date.
    /// </summary>
    public DateOnly? ResolvedDate { get; set; }

    /// <summary>
    /// Current status.
    ///
    /// Open
    /// InProgress
    /// SubmittedForReview
    /// Closed
    /// Overdue
    /// </summary>
    public string Status { get; set; }
        = "Open";

    /// <summary>
    /// Severity level.
    ///
    /// Minor
    /// Major
    /// Critical
    /// </summary>
    public string Severity { get; set; }
        = "Minor";

    /// <summary>
    /// Resolution details submitted
    /// by the industry.
    /// </summary>
    public string? ResolutionNotes { get; set; }

    /// <summary>
    /// Supporting evidence file.
    /// </summary>
    public string? EvidenceFileUrl { get; set; }
}
