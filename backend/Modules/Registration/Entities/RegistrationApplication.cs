using backend.Models.Common;
using backend.Models.Industries;
using backend.Models.Masters;

namespace backend.Models.Registration;

/// <summary>
/// A pre-approval organization application. It stores submitted information
/// without creating an operational <see cref="Industry" /> or <see cref="Plant" />.
/// </summary>
public sealed class RegistrationApplication : AuditableEntity
{
    public string ApplicationReference { get; set; } = string.Empty;

    /// <summary>
    /// SHA-256 hash of the applicant's high-entropy tracking secret. The raw
    /// secret is never persisted.
    /// </summary>
    public string TrackingSecretHash { get; set; } = string.Empty;

    /// <summary>
    /// Hashed password to provision the applicant account after approval.
    /// Null for applications submitted before password-at-registration.
    /// </summary>
    public string? ApplicantPasswordHash { get; set; }

    public string Status { get; set; } = RegistrationApplicationStatuses.Submitted;

    public string CompanyName { get; set; } = string.Empty;

    public string GSTIN { get; set; } = string.Empty;

    public string CIN { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string? Website { get; set; }

    public string RegisteredAddress { get; set; } = string.Empty;

    public int FoundedYear { get; set; }

    public int EmployeeCount { get; set; }

    public Guid SectorId { get; set; }

    public Sector Sector { get; set; } = null!;

    public string PrimaryPlantName { get; set; } = string.Empty;

    public string PrimaryPlantCode { get; set; } = string.Empty;

    public string PrimaryPlantType { get; set; } = string.Empty;

    public string PrimaryPlantAddress { get; set; } = string.Empty;

    public decimal PrimaryPlantAnnualCapacity { get; set; }

    public int PrimaryPlantEmployeeCount { get; set; }

    public decimal? PrimaryPlantLatitude { get; set; }

    public decimal? PrimaryPlantLongitude { get; set; }

    public string PrimaryContactName { get; set; } = string.Empty;

    public string PrimaryContactDesignation { get; set; } = string.Empty;

    public string PrimaryContactEmail { get; set; } = string.Empty;

    public string PrimaryContactPhone { get; set; } = string.Empty;

    /// <summary>
    /// The organization created exactly once during a later approval workflow.
    /// </summary>
    public Guid? ApprovedIndustryId { get; set; }

    public Industry? ApprovedIndustry { get; set; }

    public DateTime? ReviewStartedAt { get; set; }

    public DateTime? DecisionAt { get; set; }

    public ICollection<RegistrationApplicationStatusHistory> StatusHistory { get; set; }
        = new List<RegistrationApplicationStatusHistory>();

    public ICollection<RegistrationInformationRequest> InformationRequests { get; set; }
        = new List<RegistrationInformationRequest>();

    public ICollection<RegistrationApplicationDocument> Documents { get; set; }
        = new List<RegistrationApplicationDocument>();
}
