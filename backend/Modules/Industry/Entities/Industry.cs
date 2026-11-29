using backend.Models.Common;
using backend.Models.Identity;
using backend.Models.Masters;

namespace backend.Models.Industries;

/// <summary>
/// Represents a registered organization participating
/// in the Circular Economy Platform.
///
/// This is the root entity for the Industry Portal.
///
/// Examples:
/// - ABC Steel Limited
/// - Green Cement Co.
/// - Metro Alloy Works
///
/// Every industry belongs to a Sector and may contain
/// multiple Plants, Users, Contacts, Documents,
/// ESG Profiles, Waste Inventories and Transactions.
/// </summary>
public class Industry : AuditableEntity
{
    /// <summary>
    /// Legal registered company name.
    /// </summary>
    public string CompanyName { get; set; }
        = string.Empty;

    /// <summary>
    /// Platform registration identifier.
    ///
    /// Example:
    /// IND-MH-00124
    /// </summary>
    public string RegistrationId { get; set; }
        = string.Empty;

    /// <summary>
    /// Goods and Services Tax Identification Number.
    /// </summary>
    public string GSTIN { get; set; }
        = string.Empty;

    /// <summary>
    /// Corporate Identification Number.
    /// </summary>
    public string CIN { get; set; }
        = string.Empty;

    /// <summary>
    /// Official organization email.
    /// </summary>
    public string Email { get; set; }
        = string.Empty;

    /// <summary>
    /// Primary organization phone number.
    /// </summary>
    public string Phone { get; set; }
        = string.Empty;

    /// <summary>
    /// Public website URL.
    /// </summary>
    public string? Website { get; set; }

    /// <summary>
    /// Registered head office address.
    /// </summary>
    public string RegisteredAddress { get; set; }
        = string.Empty;

    /// <summary>
    /// Year organization was established.
    /// </summary>
    public int FoundedYear { get; set; }

    /// <summary>
    /// Total employee count.
    /// </summary>
    public int EmployeeCount { get; set; }

    /// <summary>
    /// Industry operational status.
    ///
    /// PendingApproval
    /// Active
    /// Suspended
    /// Rejected
    /// </summary>
    public string Status { get; set; }
        = "PendingApproval";

    /// <summary>
    /// Industry sector reference.
    /// </summary>
    public Guid SectorId { get; set; }

    /// <summary>
    /// Sector navigation property.
    /// </summary>
    public Sector Sector { get; set; } = null!;

    /// <summary>
    /// Company logo file URL.
    /// </summary>
    public string? LogoUrl { get; set; }

    /// <summary>
    /// Industries can operate multiple plants.
    /// </summary>
    public ICollection<Plant> Plants
    { get; set; } = new List<Plant>();

    /// <summary>
    /// Registered platform users.
    /// </summary>
    public ICollection<User> Users
    { get; set; } = new List<User>();

    /// <summary>
    /// Organization contacts.
    /// </summary>
    public ICollection<ContactPerson> Contacts
    { get; set; } = new List<ContactPerson>();

    /// <summary>
    /// Uploaded company documents.
    /// </summary>
    public ICollection<IndustryDocument> Documents
    { get; set; } = new List<IndustryDocument>();

    /// <summary>
    /// ESG profile definitions.
    /// </summary>
    public ICollection<ESGProfile> ESGProfiles
    { get; set; } = new List<ESGProfile>();
}
