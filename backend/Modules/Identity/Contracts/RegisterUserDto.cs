namespace backend.DTOs.Auth;

/// <summary>
/// Represents user registration information
/// required to create a new account.
///
/// This DTO is primarily used during onboarding
/// and administrative user creation workflows.
/// </summary>
public class RegisterUserDto
{
    /// <summary>
    /// Industry associated with the user.
    ///
    /// May be null for platform-level users such as
    /// Super Administrators.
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
    /// Email address that will be used for login.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Primary contact number.
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// Plain text password provided during registration.
    ///
    /// This value should be hashed before storage.
    /// </summary>
    public string Password { get; set; } = string.Empty;
}
