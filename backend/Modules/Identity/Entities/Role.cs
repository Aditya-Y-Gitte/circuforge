using backend.Models.Common;

namespace backend.Models.Identity;

/// <summary>
/// System role definition.
///
/// Controls application authorization
/// and feature access.
///
/// Examples:
/// - SUPER_ADMIN
/// - INDUSTRY_ADMIN
/// - PLANT_USER
/// - GOVERNMENT_USER
/// - COMPLIANCE_OFFICER
/// - VIEWER
///
/// Roles are assigned to users
/// through the UserRole bridge table.
/// </summary>
public class Role : BaseEntity
{
    /// <summary>
    /// Unique role name.
    ///
    /// Example:
    /// SUPER_ADMIN
    /// </summary>
    public string Name { get; set; }
        = string.Empty;

    /// <summary>
    /// Human-readable display name.
    ///
    /// Example:
    /// Super Administrator
    /// </summary>
    public string DisplayName { get; set; }
        = string.Empty;

    /// <summary>
    /// Detailed role description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Indicates whether the role is active.
    /// </summary>
    public bool IsActive { get; set; }
        = true;

    /// <summary>
    /// Users assigned to this role.
    /// </summary>
    public ICollection<UserRole> UserRoles
    { get; set; } = new List<UserRole>();
}
