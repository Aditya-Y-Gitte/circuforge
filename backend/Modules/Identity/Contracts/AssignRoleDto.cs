namespace backend.DTOs.Roles;

/// <summary>
/// Represents a role assignment request.
///
/// Used to assign a role to a user.
/// </summary>
public class AssignRoleDto
{
    /// <summary>
    /// Identifier of the user receiving the role.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Identifier of the role being assigned.
    /// </summary>
    public Guid RoleId { get; set; }
}
