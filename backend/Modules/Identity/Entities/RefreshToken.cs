using backend.Models.Common;

namespace backend.Models.Identity;

/// <summary>
/// Represents a persisted refresh-token session.
///
/// Refresh tokens support access-token renewal, logout,
/// session revocation, token rotation, and reuse detection.
/// </summary>
/// <remarks>
/// The raw refresh token must never be stored. Only a
/// deterministic cryptographic hash is persisted.
/// </remarks>
public class RefreshToken : BaseEntity
{
    /// <summary>
    /// Gets or sets the identifier of the user who owns
    /// the refresh-token session.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the user who owns the session.
    /// </summary>
    public User User { get; set; }
        = null!;

    /// <summary>
    /// Gets or sets the SHA-256 hash of the raw refresh token.
    /// </summary>
    /// <remarks>
    /// The client receives the raw token once. Database lookups
    /// are performed using the hash of the presented token.
    /// </remarks>
    public string TokenHash { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the verified role selected for this session.
    /// </summary>
    /// <remarks>
    /// This preserves the session role during refresh-token
    /// rotation and prevents the client from changing roles
    /// during refresh.
    /// </remarks>
    public string Role { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the UTC timestamp at which the refresh token
    /// expires.
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp at which the refresh token
    /// was revoked.
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// Gets or sets the hash of the replacement token created
    /// when this token was rotated.
    /// </summary>
    public string? ReplacedByTokenHash { get; set; }

    /// <summary>
    /// Gets or sets the reason the token was revoked.
    /// </summary>
    /// <remarks>
    /// Example values include Logout, Rotation, PasswordChanged,
    /// PasswordReset, AdministrativelyRevoked, and ReuseDetected.
    /// </remarks>
    public string? RevocationReason { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp at which the token was
    /// successfully used most recently.
    /// </summary>
    public DateTime? LastUsedAt { get; set; }

    /// <summary>
    /// Gets or sets device or client information associated
    /// with the session.
    /// </summary>
    public string? DeviceInfo { get; set; }

    /// <summary>
    /// Gets or sets the IP address from which the session
    /// was created.
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// Gets a value indicating whether the token has been revoked.
    /// </summary>
    public bool IsRevoked =>
        RevokedAt.HasValue;
}
