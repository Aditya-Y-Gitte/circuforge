namespace backend.DTOs.Auth;

/// <summary>
/// Represents the credentials and session preferences supplied
/// by a user during authentication.
/// </summary>
/// <remarks>
/// A user may have multiple assigned roles. The selected role
/// must match an active role assigned to the user's account.
///
/// The remember-me preference affects the refresh-token lifetime.
/// It must not be used to create an excessively long-lived
/// access token.
/// </remarks>
public class LoginRequestDto
{
    /// <summary>
    /// Gets or sets the user's registered email address.
    /// </summary>
    public string Email { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the user's account password.
    /// </summary>
    public string Password { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the role selected for the authenticated session.
    /// </summary>
    /// <remarks>
    /// Example values include SUPER_ADMIN, INDUSTRY_ADMIN,
    /// PLANT_USER, GOVERNMENT_USER, COMPLIANCE_OFFICER,
    /// and VIEWER.
    /// </remarks>
    public string Role { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the user requests
    /// an extended refresh-token session.
    /// </summary>
    public bool RememberMe { get; set; }
}
