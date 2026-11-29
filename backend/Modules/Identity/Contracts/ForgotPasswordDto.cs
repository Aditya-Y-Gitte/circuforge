namespace backend.DTOs.Auth;

/// <summary>
/// Represents a request for password-recovery guidance.
/// </summary>
/// <remarks>
/// The public response must remain identical regardless of whether
/// the supplied email is registered. Reset codes are issued only by
/// authorized administrators; this endpoint never creates a token.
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
