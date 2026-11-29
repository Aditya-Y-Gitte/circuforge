using backend.Models.Common;
using backend.Models.Identity;

namespace backend.Models.Notifications;

using backend.Enums;


/// <summary>
/// Platform notification delivered to a user.
///
/// Notifications are generated from
/// various system events across the platform:
///
/// - Marketplace Activity
/// - Exchange Matches
/// - Transaction Updates
/// - Shipment Events
/// - Compliance Alerts
/// - Certificate Expiry
/// - Registration Lifecycle
/// - User Management
/// - System Announcements
///
/// Notifications appear inside:
///
/// - Industry Notification Center
/// - Government Notification Center
/// - Super Admin Notification Center
///
/// Notifications may optionally link
/// back to a specific entity.
/// </summary>
public class Notification : AuditableEntity
{
    /// <summary>
    /// Recipient user.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Recipient navigation.
    /// </summary>
    public User User { get; set; }
        = null!;

    /// <summary>
    /// Notification reference number.
    ///
    /// Example:
    /// NOT-2026-001254
    /// </summary>
    public string NotificationNumber { get; set; }
        = string.Empty;

    /// <summary>
    /// Notification category.
    ///
    /// Marketplace
    /// Exchange
    /// Transaction
    /// Shipment
    /// Compliance
    /// Certificate
    /// UserManagement
    /// System
    /// </summary>
    public string Category { get; set; }
        = string.Empty;

    /// <summary>
    /// Notification title.
    ///
    /// Example:
    /// New Buyer Match Found
    /// </summary>
    public string Title { get; set; }
        = string.Empty;

    /// <summary>
    /// Detailed notification content.
    /// </summary>
    public string Message { get; set; }
        = string.Empty;

    /// <summary>
    /// Notification severity.
    ///
    /// Info
    /// Success
    /// Warning
    /// Error
    /// Critical
    /// </summary>
    public NotificationSeverity Severity { get; set; }
    = NotificationSeverity.Info;

    /// <summary>
    /// Notification priority.
    ///
    /// Low
    /// Normal
    /// High
    /// Urgent
    /// </summary>
    public string Priority { get; set; }
        = "Normal";

    /// <summary>
    /// Indicates whether user
    /// has opened the notification.
    /// </summary>
    public bool IsRead { get; set; }

    /// <summary>
    /// Date and time notification
    /// was read.
    /// </summary>
    public DateTime? ReadAt { get; set; }

    /// <summary>
    /// Indicates whether the user
    /// archived the notification.
    /// </summary>
    public bool IsArchived { get; set; }

    /// <summary>
    /// Related entity identifier.
    ///
    /// Examples:
    /// TransactionId
    /// ListingId
    /// CertificateId
    /// </summary>
    public Guid? ReferenceId { get; set; }

    /// <summary>
    /// Related entity type.
    ///
    /// Transaction
    /// MarketplaceListing
    /// ExchangeProposal
    /// ComplianceCertificate
    /// Shipment
    /// </summary>
    public string? ReferenceType { get; set; }

    /// <summary>
    /// Deep link for UI navigation.
    ///
    /// Example:
    /// /industry/transactions/123
    /// </summary>
    public string? ActionUrl { get; set; }

    /// <summary>
    /// Indicates whether
    /// notification has expired.
    /// </summary>
    public bool IsExpired { get; set; }

    /// <summary>
    /// Expiry date.
    ///
    /// Null means permanent notification.
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Delivery channel.
    ///
    /// InApp
    /// Email
    /// SMS
    /// Push
    /// Teams
    /// </summary>
    public string Channel { get; set; }
        = "InApp";
}
