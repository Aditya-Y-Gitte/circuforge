namespace backend.DTOs.ContactPersons;

/// <summary>
/// Represents contact information for an
/// industry or plant representative.
///
/// Contact persons are used for operational,
/// compliance, and marketplace communications.
/// </summary>
public class ContactPersonDto
{
    /// <summary>
    /// Unique identifier of the contact person.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Parent industry identifier.
    /// </summary>
    public Guid IndustryId { get; set; }

    /// <summary>
    /// Associated plant identifier.
    /// May be null if the contact is industry-wide.
    /// </summary>
    public Guid? PlantId { get; set; }

    /// <summary>
    /// Full name of the contact person.
    /// </summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Job title or designation.
    /// </summary>
    public string Designation { get; set; } = string.Empty;

    /// <summary>
    /// Official email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Contact phone number.
    /// </summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Indicates whether this is the primary
    /// point of contact.
    /// </summary>
    public bool IsPrimary { get; set; }
}
