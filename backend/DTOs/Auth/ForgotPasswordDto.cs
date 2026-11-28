namespace backend.DTOs.Auth;

/// <summary>
/// Represents a request to begin the password-recovery process.
/// </summary>
/// <remarks>
/// The public response to this request must remain identical
/// regardless of whether the supplied email is registered. This
/// prevents attackers from discovering existing user accounts.
/// </remarks>
public class ForgotPasswordDto
{
    /// <summary>
    /// Gets or sets the email address for which password recovery
    /// is requested.
    /// </summary>
    public string Email { get; set; }
        = string.Empty;
}