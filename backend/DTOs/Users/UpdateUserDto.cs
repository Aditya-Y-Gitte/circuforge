namespace backend.DTOs.Users;

/// <summary>
/// Represents editable user information.
///
/// Used when updating an existing user account.
/// </summary>
public class UpdateUserDto
{
    /// <summary>
    /// Industry associated with the user.
    /// </summary>
    public Guid? IndustryId { get; set; }

    /// <summary>
    /// Updated first name.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// Updated last name.
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Updated phone number.
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// Updated profile image URL.
    /// </summary>
    public string? ProfileImageUrl { get; set; }

    /// <summary>
    /// Indicates whether the account
    /// should remain active.
    /// </summary>
    public bool IsActive { get; set; }
}