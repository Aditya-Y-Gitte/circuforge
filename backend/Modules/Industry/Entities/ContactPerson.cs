using backend.Models.Common;

namespace backend.Models.Industries;

/// <summary>
/// Authorized company contact.
///
/// Contacts can belong either to:
/// - Company Level
/// - Plant Level
///
/// Examples:
/// Sustainability Manager
/// Plant Manager
/// Compliance Officer
/// </summary>
public class ContactPerson : AuditableEntity
{
    /// <summary>
    /// Parent Industry.
    /// </summary>
    public Guid IndustryId { get; set; }

    /// <summary>
    /// Optional Plant Assignment.
    /// </summary>
    public Guid? PlantId { get; set; }

    /// <summary>
    /// Industry Navigation.
    /// </summary>
    public Industry Industry { get; set; }
        = null!;

    /// <summary>
    /// Assigned Plant.
    /// </summary>
    public Plant? Plant { get; set; }

    /// <summary>
    /// Full contact name.
    /// </summary>
    public string FullName { get; set; }
        = string.Empty;

    /// <summary>
    /// Job designation.
    /// </summary>
    public string Designation { get; set; }
        = string.Empty;

    /// <summary>
    /// Email address.
    /// </summary>
    public string Email { get; set; }
        = string.Empty;

    /// <summary>
    /// Contact phone.
    /// </summary>
    public string Phone { get; set; }
        = string.Empty;

    /// <summary>
    /// Indicates primary business contact.
    /// </summary>
    public bool IsPrimary { get; set; }
}
