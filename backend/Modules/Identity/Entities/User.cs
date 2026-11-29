using backend.Models.Common;
using backend.Models.Industries;
using backend.Models.Notifications;

namespace backend.Models.Identity;

/// <summary>
/// Authenticated platform user.
///
/// Every login account is represented
/// by a User entity.
///
/// Users may belong to:
/// - Industry Portal
/// - Government Portal
/// - Super Admin Portal
///
/// A user may hold multiple roles
/// through the UserRole table.
/// </summary>
public class User : AuditableEntity
{
    /// <summary>
    /// Related Industry.
    ///
    /// Null for Super Admin users.
    /// </summary>
    public Guid? IndustryId { get; set; }

    /// <summary>
    /// Parent Industry.
    /// </summary>
    public Industry? Industry { get; set; }

    /// <summary>
    /// First name.
    /// </summary>
    public string FirstName { get; set; }
        = string.Empty;

    /// <summary>
    /// Last name.
    /// </summary>
    public string LastName { get; set; }
        = string.Empty;

    /// <summary>
    /// Full user name.
    ///
    /// Not persisted.
    /// </summary>
    public string FullName =>
        $"{FirstName} {LastName}".Trim();

    /// <summary>
    /// Login email.
    ///
    /// Must be unique.
    /// </summary>
    public string Email { get; set; }
        = string.Empty;

    /// <summary>
    /// Contact phone number.
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// Secure password hash.
    ///
    /// Never store raw passwords.
    /// </summary>
    public string PasswordHash { get; set; }
        = string.Empty;

    /// <summary>
    /// Profile image URL.
    /// </summary>
    public string? ProfileImageUrl { get; set; }

    /// <summary>
    /// Indicates whether account is active.
    /// </summary>
    public bool IsActive { get; set; }
        = true;

    /// <summary>
    /// Indicates whether email is verified.
    /// </summary>
    public bool EmailVerified { get; set; }

    /// <summary>
    /// Last successful login timestamp.
    /// </summary>
    public DateTime? LastLoginAt { get; set; }

    /// <summary>
    /// Gets or sets the number of consecutive failed login attempts.
    ///
    /// This value is reset after a successful login or successful
    /// password reset.
    /// </summary>
    public int FailedLoginAttempts { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp until which the account is
    /// temporarily locked.
    ///
    /// A null value indicates that the account is not currently
    /// subject to a timed lockout.
    /// </summary>
    public DateTime? LockoutEnd { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp of the most recent failed
    /// login attempt.
    /// </summary>
    public DateTime? LastFailedLoginAt { get; set; }

    /// <summary>
    /// Gets a value indicating whether the account is currently
    /// within its temporary lockout period.
    /// </summary>
    /// <remarks>
    /// This convenience value is not persisted. Authentication
    /// workflows should normally compare LockoutEnd using
    /// IDateTimeProvider so time-dependent behavior remains testable.
    /// </remarks>
    public bool IsLockedOut =>
        LockoutEnd.HasValue &&
        LockoutEnd.Value > DateTime.UtcNow;

    /// <summary>
    /// User roles.
    /// </summary>
    public ICollection<UserRole> UserRoles
    { get; set; } = new List<UserRole>();

    /// <summary>
    /// Active refresh tokens.
    /// </summary>
    public ICollection<RefreshToken> RefreshTokens
    { get; set; } = new List<RefreshToken>();

    /// <summary>
    /// Gets or sets password-reset tokens issued for this account.
    /// </summary>
    public ICollection<PasswordResetToken> PasswordResetTokens
        { get; set; } = new List<PasswordResetToken>();

    /// <summary>
    /// User notifications.
    /// </summary>
    public ICollection<Notification> Notifications
    { get; set; } = new List<Notification>();

    /// <summary>
    /// Notification preferences.
    /// </summary>
    public ICollection<NotificationPreference>
        NotificationPreferences
    { get; set; } = new List<NotificationPreference>();
}
