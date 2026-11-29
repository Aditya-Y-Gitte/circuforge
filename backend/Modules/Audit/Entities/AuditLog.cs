using backend.Models.Common;
using backend.Models.Identity;

namespace backend.Models.Audit;

/// <summary>
/// System-wide audit trail.
///
/// This entity records every important action
/// performed within the platform.
///
/// Audit logs are critical for:
///
/// - Government Compliance
/// - Regulatory Investigations
/// - Security Monitoring
/// - Change Tracking
/// - User Accountability
/// - Data Recovery Analysis
/// - Industry Audits
///
/// Examples:
///
/// User Login
/// User Created
/// Industry Approved
/// Waste Listing Published
/// Exchange Proposal Accepted
/// Transaction Cancelled
/// Compliance Submission Rejected
///
/// Audit records should NEVER be modified
/// or deleted after creation.
/// </summary>
public class AuditLog : BaseEntity
{
    /// <summary>
    /// User who performed the action.
    ///
    /// Null for:
    /// - System generated events
    /// - Background jobs
    /// - Scheduled processes
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// User navigation.
    /// </summary>
    public User? User { get; set; }

    /// <summary>
    /// User display name at the time
    /// of the event.
    ///
    /// Stored historically to preserve
    /// audit integrity even if the user
    /// profile changes later.
    /// </summary>
    public string? UserName { get; set; }

    /// <summary>
    /// User email at the time of action.
    /// </summary>
    public string? UserEmail { get; set; }

    /// <summary>
    /// Functional module where
    /// the event occurred.
    ///
    /// Examples:
    ///
    /// Authentication
    /// Industry
    /// WasteManagement
    /// Marketplace
    /// Exchange
    /// Transactions
    /// Compliance
    /// Notifications
    /// Administration
    /// </summary>
    public string Module { get; set; }
        = string.Empty;

    /// <summary>
    /// Business entity affected.
    ///
    /// Examples:
    ///
    /// User
    /// Industry
    /// Plant
    /// WasteInventory
    /// MarketplaceListing
    /// ExchangeProposal
    /// Transaction
    /// ComplianceSubmission
    /// </summary>
    public string EntityName { get; set; }
        = string.Empty;

    /// <summary>
    /// Identifier of affected entity.
    /// </summary>
    public Guid? EntityId { get; set; }

    /// <summary>
    /// Action performed.
    ///
    /// Create
    /// Update
    /// Delete
    /// Approve
    /// Reject
    /// Submit
    /// Login
    /// Logout
    /// Export
    /// Upload
    /// Download
    /// </summary>
    public string Action { get; set; }
        = string.Empty;

    /// <summary>
    /// Severity classification.
    ///
    /// Information
    /// Warning
    /// Error
    /// Critical
    /// </summary>
    public string Severity { get; set; }
        = "Information";

    /// <summary>
    /// Detailed event description.
    ///
    /// Example:
    ///
    /// "Industry ABC Steel Ltd approved
    /// by Super Administrator"
    /// </summary>
    public string Description { get; set; }
        = string.Empty;

    /// <summary>
    /// Original entity state before modification.
    ///
    /// Stored as JSON.
    ///
    /// Example:
    /// {
    ///   "Status":"Pending"
    /// }
    /// </summary>
    public string? OldValuesJson { get; set; }

    /// <summary>
    /// Updated entity state after modification.
    ///
    /// Stored as JSON.
    ///
    /// Example:
    /// {
    ///   "Status":"Approved"
    /// }
    /// </summary>
    public string? NewValuesJson { get; set; }

    /// <summary>
    /// Fields modified during update.
    ///
    /// Example:
    /// ["Status","ApprovedBy"]
    /// </summary>
    public string? ChangedColumnsJson { get; set; }

    /// <summary>
    /// User IP Address.
    ///
    /// Useful for:
    /// - Investigations
    /// - Security Reviews
    /// - Compliance Audits
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// Browser / client information.
    ///
    /// Example:
    /// Chrome 145 Windows 11
    /// Edge Android
    /// </summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// Correlation identifier.
    ///
    /// Used to trace related events
    /// occurring within the same request.
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Request execution duration.
    ///
    /// Unit:
    /// Milliseconds
    /// </summary>
    public long? DurationMs { get; set; }

    /// <summary>
    /// Indicates whether action succeeded.
    /// </summary>
    public bool IsSuccess { get; set; } = true;

    /// <summary>
    /// Exception details if action failed.
    ///
    /// Stores sanitized error information.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Timestamp when action occurred.
    ///
    /// Stored in UTC.
    /// </summary>
    public DateTime EventTimestamp { get; set; }
        = DateTime.UtcNow;
}
