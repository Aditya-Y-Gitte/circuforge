using backend.Models.Common;
using backend.Models.Identity;

namespace backend.Models.Notifications;

/// <summary>
/// User notification preferences.
///
/// Defines:
///
/// - Which events trigger notifications
/// - Delivery channels
/// - Email preferences
/// - SMS preferences
/// - Push notification settings
///
/// Each user can configure
/// notification behavior independently.
///
/// Examples:
///
/// Marketplace Alerts
/// ✅ In-App
/// ✅ Email
/// ❌ SMS
///
/// Certificate Expiry
/// ✅ In-App
/// ✅ Email
/// ✅ SMS
/// </summary>
public class NotificationPreference : AuditableEntity
{
    /// <summary>
    /// Owning user.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// User navigation.
    /// </summary>
    public User User { get; set; }
        = null!;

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
    public string NotificationType { get; set; }
        = string.Empty;

    /// <summary>
    /// Enable in-app notifications.
    /// </summary>
    public bool InAppEnabled { get; set; }
        = true;

    /// <summary>
    /// Enable email notifications.
    /// </summary>
    public bool EmailEnabled { get; set; }
        = true;

    /// <summary>
    /// Enable SMS notifications.
    /// </summary>
    public bool SmsEnabled { get; set; }

    /// <summary>
    /// Enable push notifications.
    /// </summary>
    public bool PushEnabled { get; set; }

    /// <summary>
    /// Enable Microsoft Teams notifications.
    /// </summary>
    public bool TeamsEnabled { get; set; }

    /// <summary>
    /// Minimum priority required
    /// to trigger notifications.
    ///
    /// Low
    /// Normal
    /// High
    /// Urgent
    /// </summary>
    public string MinimumPriority { get; set; }
        = "Normal";

    /// <summary>
    /// Indicates whether
    /// notifications of this type
    /// are completely disabled.
    /// </summary>
    public bool IsEnabled { get; set; }
        = true;
}
