namespace backend.DTOs.Auth;

/// <summary>
/// Represents a request to reset an account password using a
/// secure, expiring, single-use reset token.
/// </summary>
public class ResetPasswordDto
{
    /// <summary>
    /// Gets or sets the email address associated with the account.
    /// </summary>
    public string Email { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the one-time password-reset code provided to the user
    /// by an authorized administrator.
    /// </summary>
    /// <remarks>
    /// The code must be valid, unexpired, unused, and associated
    /// with the account identified by the supplied email address.
    /// </remarks>
    public string Token { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the new password.
    /// </summary>
    public string NewPassword { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the confirmation of the new password.
    /// </summary>
    public string ConfirmPassword { get; set; }
        = string.Empty;
}
