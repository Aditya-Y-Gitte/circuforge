namespace backend.DTOs.Users;

/// <summary>
/// Represents an account activation change.
/// </summary>
public class UpdateUserStatusDto
{
    public bool IsActive { get; set; }
}
