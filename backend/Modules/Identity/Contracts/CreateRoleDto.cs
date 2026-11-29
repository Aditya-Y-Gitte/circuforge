namespace backend.DTOs.Roles;

/// <summary>
/// Represents the information required
/// to create a new role.
/// </summary>
public class CreateRoleDto
{
    /// <summary>
    /// Internal role name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// User-friendly role name.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Optional description of the role.
    /// </summary>
    public string? Description { get; set; }
}
