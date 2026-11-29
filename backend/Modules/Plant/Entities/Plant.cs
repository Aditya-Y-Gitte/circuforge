using backend.Models.Common;
using backend.Models.Masters;

namespace backend.Models.Industries;

/// <summary>
/// Represents a physical operating facility.
///
/// Examples:
/// - Pune Manufacturing Plant
/// - Mumbai Processing Unit
/// - Nashik Recycling Facility
///
/// A plant is the operational source of:
/// - Waste Inventory
/// - Marketplace Listings
/// - Transactions
/// - ESG Metrics
/// </summary>
public class Plant : AuditableEntity
{
    /// <summary>
    /// Parent Industry Id.
    /// </summary>
    public Guid IndustryId { get; set; }

    /// <summary>
    /// Parent Industry.
    /// </summary>
    public Industry Industry { get; set; }
        = null!;

    /// <summary>
    /// Geographic location used for state-level reporting.
    /// </summary>
    public Guid? LocationId { get; set; }

    /// <summary>
    /// Geographic location associated with this facility.
    /// </summary>
    public Location? Location { get; set; }

    /// <summary>
    /// Plant name.
    /// </summary>
    public string Name { get; set; }
        = string.Empty;

    /// <summary>
    /// Internal plant code.
    ///
    /// Example:
    /// PLT-MH-001
    /// </summary>
    public string PlantCode { get; set; }
        = string.Empty;

    /// <summary>
    /// Plant type.
    ///
    /// Manufacturing Plant
    /// Processing Unit
    /// Warehouse
    /// Recycling Facility
    /// </summary>
    public string PlantType { get; set; }
        = string.Empty;

    /// <summary>
    /// Address of facility.
    /// </summary>
    public string Address { get; set; }
        = string.Empty;

    /// <summary>
    /// Maximum annual throughput.
    /// </summary>
    public decimal AnnualCapacity { get; set; }

    /// <summary>
    /// Number of employees.
    /// </summary>
    public int EmployeeCount { get; set; }

    /// <summary>
    /// GPS latitude.
    /// </summary>
    public decimal? Latitude { get; set; }

    /// <summary>
    /// GPS longitude.
    /// </summary>
    public decimal? Longitude { get; set; }

    /// <summary>
    /// Indicates primary company plant.
    /// </summary>
    public bool IsPrimary { get; set; }

    /// <summary>
    /// Operational status.
    ///
    /// Active
    /// Inactive
    /// Maintenance
    /// Closed
    /// </summary>
    public string Status { get; set; }
        = PlantStatuses.Active;

    /// <summary>
    /// Indicates whether government verification has approved this facility.
    /// This is independent from the operational <see cref="Status"/>.
    /// </summary>
    public bool IsVerified { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public Guid? VerifiedByUserId { get; set; }

    public string? VerificationNotes { get; set; }

    /// <summary>
    /// Plant-specific contacts.
    /// </summary>
    public ICollection<ContactPerson> Contacts
    { get; set; } = new List<ContactPerson>();
}
