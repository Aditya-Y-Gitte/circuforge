namespace backend.DTOs.ContactPersons;

/// <summary>
/// Represents the primary-contact information supplied while updating
/// the authenticated industry's company profile.
/// </summary>
public class UpdatePrimaryContactDto
{
    /// <summary>Gets or sets the existing contact identifier. Null creates a new contact.</summary>
    public Guid? ContactPersonId { get; set; }

    /// <summary>Gets or sets the contact person's full name.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Gets or sets the contact person's designation.</summary>
    public string Designation { get; set; } = string.Empty;

    /// <summary>Gets or sets the contact person's email address.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the contact person's phone number.</summary>
    public string Phone { get; set; } = string.Empty;
}
