namespace backend.Models.Common;

/// <summary>
/// Extends BaseEntity with user auditing.
///
/// Used for:
/// - Compliance
/// - Reviews
/// - Investigations
/// - Change tracking
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    /// <summary>
    /// User who created the record.
    /// </summary>
    public Guid? CreatedByUserId { get; set; }

    /// <summary>
    /// User who last modified the record.
    /// </summary>
    public Guid? UpdatedByUserId { get; set; }
}