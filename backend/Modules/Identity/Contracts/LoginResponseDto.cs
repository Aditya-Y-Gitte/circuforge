namespace backend.DTOs.Auth;

/// <summary>
/// Represents the authenticated session returned after successful
/// credential, account, and selected-role validation.
/// </summary>
public class LoginResponseDto
{
    /// <summary>
    /// Gets or sets a value indicating whether authentication
    /// completed successfully.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the short-lived JWT access token used to
    /// authorize protected API requests.
    /// </summary>
    public string AccessToken { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the refresh token used to renew the
    /// authenticated session.
    /// </summary>
    /// <remarks>
    /// The raw refresh token must be returned to the client only
    /// once. It must not be logged or stored as plaintext in the
    /// database.
    /// </remarks>
    public string RefreshToken { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the number of seconds remaining before the
    /// access token expires.
    /// </summary>
    public int ExpiresIn { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier of the authenticated user.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the authenticated user's full name.
    /// </summary>
    public string FullName { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the authenticated user's email address.
    /// </summary>
    public string Email { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the verified role selected for the
    /// authenticated session.
    /// </summary>
    public string Role { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the organization associated with the user.
    /// </summary>
    /// <remarks>
    /// This currently maps to the user's IndustryId. It is null for
    /// platform-level users such as Super Administrators.
    /// </remarks>
    public Guid? OrganizationId { get; set; }

    /// <summary>
    /// Gets or sets the server-controlled dashboard route associated
    /// with the selected role.
    /// </summary>
    public string Dashboard { get; set; }
        = string.Empty;
}
