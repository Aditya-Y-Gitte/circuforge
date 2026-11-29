using backend.Models.Common;

namespace backend.Models.Identity;

/// <summary>
/// Represents a secure, expiring, single-use password-reset token.
/// </summary>
/// <remarks>
/// Only the cryptographic hash of the raw token is persisted.
/// The raw token is returned once to an authorized administrator
/// for handoff through an independently verified channel.
/// </remarks>
public class PasswordResetToken : BaseEntity
{
    /// <summary>
    /// Gets or sets the identifier of the user for whom the
    /// reset token was issued.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the user for whom the reset token was issued.
    /// </summary>
    public User User { get; set; }
        = null!;

    /// <summary>
    /// Gets or sets the SHA-256 hash of the raw reset token.
    /// </summary>
    public string TokenHash { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the UTC timestamp at which the reset token
    /// expires.
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp at which the reset token
    /// was successfully used.
    /// </summary>
    public DateTime? UsedAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp at which the reset token
    /// was revoked.
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// Gets or sets the reason the token was revoked.
    /// </summary>
    /// <remarks>
    /// Typical values include Replaced, PasswordChanged,
    /// AdministrativelyRevoked, and SecurityEvent.
    /// </remarks>
    public string? RevocationReason { get; set; }

    /// <summary>
    /// Gets or sets the IP address from which password recovery
    /// was requested.
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// Gets or sets device or user-agent information associated
    /// with the password-recovery request.
    /// </summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// Gets a value indicating whether the token was already used.
    /// </summary>
    public bool IsUsed =>
        UsedAt.HasValue;

    /// <summary>
    /// Gets a value indicating whether the token was revoked.
    /// </summary>
    public bool IsRevoked =>
        RevokedAt.HasValue;
}
