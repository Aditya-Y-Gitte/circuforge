namespace backend.DTOs.Users;

/// <summary>
/// Represents the information required to create
/// a new system user.
///
/// Used by administrative user creation workflows.
/// </summary>
public class CreateUserDto
{
    /// <summary>
    /// Industry to which the user belongs.
    ///
    /// Optional for platform-level users.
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
    /// Email address used for login
    /// and communication.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Contact phone number.
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// Initial account password.
    ///
    /// This value should be hashed before
    /// being stored in the database.
    /// </summary>
    public string Password { get; set; } = string.Empty;
}