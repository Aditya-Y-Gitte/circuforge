namespace backend.DTOs.Users;

/// <summary>
/// User details and the one-time password-reset code issued at creation.
/// </summary>
public class CreatedUserDto
{
    public UserDetailsDto User { get; set; } = new();

    public string ResetCode { get; set; } = string.Empty;

    public DateTime ResetCodeExpiresAt { get; set; }
}
