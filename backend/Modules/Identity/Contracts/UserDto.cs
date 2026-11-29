namespace backend.DTOs.Users;

/// <summary>
/// Represents user information returned by the system.
///
/// This DTO is commonly used in:
/// - User listings
/// - Search results
/// - Administration screens
/// - User selection dialogs
/// </summary>
public class UserDto
{
    /// <summary>
    /// Unique identifier of the user.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Industry associated with the user.
    ///
    /// May be null for platform-level users
    /// such as Super Administrators.
    /// </summary>
    public Guid? IndustryId { get; set; }

    /// <summary>
    /// User's first name.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// User's last name.
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// User's primary email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// User's contact phone number.
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// URL of the user's profile image.
    /// </summary>
    public string? ProfileImageUrl { get; set; }

    /// <summary>
    /// Indicates whether the account is active.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Indicates whether the email address
    /// has been verified.
    /// </summary>
    public bool EmailVerified { get; set; }

    /// <summary>
    /// Date and time of the user's most recent login.
    /// </summary>
    public DateTime? LastLoginAt { get; set; }
}
