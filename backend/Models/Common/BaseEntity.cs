namespace backend.Models.Common;

/// <summary>
/// Root entity inherited by every database table.
///
/// Provides:
/// - Primary Key
/// - Audit fields
/// - Soft delete support
///
/// Every persistent entity must inherit
/// from BaseEntity or AuditableEntity.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>
    /// Globally unique identifier.
    /// Used as primary key across all tables.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// UTC timestamp when record was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;

    /// <summary>
    /// UTC timestamp when record was last updated.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Soft delete indicator.
    ///
    /// False = Active
    /// True = Deleted
    /// </summary>
    public bool IsDeleted { get; set; }
}