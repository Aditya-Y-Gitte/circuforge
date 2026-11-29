namespace backend.DTOs.Auth;

/// <summary>
/// Represents the current authenticated user's active
/// session profile.
/// </summary>
public class CurrentUserDto
{
    /// <summary>
    /// Gets or sets the unique identifier of the current user.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the current user's email address.
    /// </summary>
    public string Email { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the current user's full name.
    /// </summary>
    public string FullName { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the selected role represented by the
    /// current access token.
    /// </summary>
    public string Role { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the organization associated with the user.
    /// </summary>
    /// <remarks>
    /// This currently maps to User.IndustryId. It may be null for
    /// platform-level users.
    /// </remarks>
    public Guid? OrganizationId { get; set; }
}
