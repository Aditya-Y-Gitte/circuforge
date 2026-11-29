namespace backend.DTOs.Auth;

/// <summary>
/// Represents a password-change request initiated by an
/// authenticated user.
/// </summary>
public class ChangePasswordDto
{
    /// <summary>
    /// Gets or sets the user's current password.
    /// </summary>
    /// <remarks>
    /// This password must be verified before the account password
    /// can be changed.
    /// </remarks>
    public string CurrentPassword { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the new password selected by the user.
    /// </summary>
    public string NewPassword { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the confirmation of the new password.
    /// </summary>
    public string ConfirmPassword { get; set; }
        = string.Empty;
}
