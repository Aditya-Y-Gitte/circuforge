using backend.Models.Common;

namespace backend.Models.Identity;

/// <summary>
/// Junction table implementing
/// many-to-many relationship
/// between Users and Roles.
///
/// Examples:
///
/// User:
/// Ramesh Kumar
///
/// Roles:
/// INDUSTRY_ADMIN
/// COMPLIANCE_OFFICER
///
/// One user can have multiple roles.
/// One role can belong to many users.
/// </summary>
public class UserRole : BaseEntity
{
    /// <summary>
    /// Related user.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// User navigation.
    /// </summary>
    public User User { get; set; }
        = null!;

    /// <summary>
    /// Related role.
    /// </summary>
    public Guid RoleId { get; set; }

    /// <summary>
    /// Role navigation.
    /// </summary>
    public Role Role { get; set; }
        = null!;

    /// <summary>
    /// Date role assignment was granted.
    /// </summary>
    public DateTime AssignedAt { get; set; }
        = DateTime.UtcNow;

    /// <summary>
    /// User who granted the role.
    /// </summary>
    public Guid? AssignedByUserId { get; set; }
}
