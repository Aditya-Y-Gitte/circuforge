namespace backend.DTOs.Users;

/// <summary>
/// Represents comprehensive information about a user.
///
/// This DTO is typically returned by user profile
/// and administration detail endpoints.
/// </summary>
public class UserDetailsDto : UserDto
{
    /// <summary>
    /// Name of the industry associated with the user.
    /// </summary>
    public string? IndustryName { get; set; }

    /// <summary>
    /// Collection of roles assigned to the user.
    ///
    /// Examples:
    /// - Super Admin
    /// - Industry Admin
    /// - Plant User
    /// - Government User
    /// </summary>
    public List<string> Roles { get; set; } = new();

    /// <summary>
    /// Date and time when the account was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Date and time when the account was last updated.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
}
