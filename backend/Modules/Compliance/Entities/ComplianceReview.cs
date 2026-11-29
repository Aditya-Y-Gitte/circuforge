using backend.Models.Common;
using backend.Models.Identity;

namespace backend.Models.Compliance;

/// <summary>
/// Government review of a compliance submission.
///
/// Review determines whether the submission:
///
/// - Meets regulations
/// - Requires clarification
/// - Requires corrective actions
/// - Can be approved
///
/// A submission may undergo multiple reviews.
/// </summary>
public class ComplianceReview : AuditableEntity
{
    /// <summary>
    /// Submission under review.
    /// </summary>
    public Guid ComplianceSubmissionId { get; set; }

    /// <summary>
    /// Submission navigation.
    /// </summary>
    public ComplianceSubmission ComplianceSubmission
    { get; set; } = null!;

    /// <summary>
    /// Reviewing government officer.
    /// </summary>
    public Guid ReviewerUserId { get; set; }

    /// <summary>
    /// Reviewer navigation.
    /// </summary>
    public User Reviewer { get; set; }
        = null!;

    /// <summary>
    /// Review date.
    /// </summary>
    public DateTime ReviewDate { get; set; }

    /// <summary>
    /// Review outcome.
    ///
    /// Approved
    /// Rejected
    /// ClarificationRequired
    /// CorrectiveActionRequired
    /// </summary>
    public string ReviewStatus { get; set; }
        = string.Empty;

    /// <summary>
    /// Detailed review comments.
    /// </summary>
    public string Comments { get; set; }
        = string.Empty;

    /// <summary>
    /// Risk level assigned.
    ///
    /// Low
    /// Medium
    /// High
    /// Critical
    /// </summary>
    public string RiskLevel { get; set; }
        = "Low";

    /// <summary>
    /// Corrective actions raised from review.
    /// </summary>
    public ICollection<CorrectiveAction> CorrectiveActions
    { get; set; } = new List<CorrectiveAction>();
}
