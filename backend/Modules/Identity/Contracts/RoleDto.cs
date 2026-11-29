namespace backend.DTOs.Roles;

/// <summary>
/// Represents a system role that can be assigned
/// to one or more users.
///
/// Roles are used to control authorization
/// and portal access throughout the platform.
/// </summary>
public class RoleDto
{
    /// <summary>
    /// Unique identifier of the role.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Internal system role name.
    ///
    /// Examples:
    /// SUPER_ADMIN
    /// INDUSTRY_ADMIN
    /// GOVERNMENT_USER
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// User-friendly display name.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Description explaining the purpose
    /// of the role.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Indicates whether the role is active.
    /// </summary>
    public bool IsActive { get; set; }
}
