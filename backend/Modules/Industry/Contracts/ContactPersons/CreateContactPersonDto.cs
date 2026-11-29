namespace backend.DTOs.ContactPersons;

/// <summary>
/// Represents information required to create
/// a new contact person.
/// </summary>
public class CreateContactPersonDto
{
    /// <summary>
    /// Parent industry identifier.
    /// </summary>
    public Guid IndustryId { get; set; }

    /// <summary>
    /// Associated plant identifier.
    /// May be null.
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
    /// Indicates whether this person should
    /// be marked as the primary contact.
    /// </summary>
    public bool IsPrimary { get; set; }
}
