namespace backend.Modules.Registration.Contracts;

/// <summary>
/// Full application detail available only to government reviewers.
/// </summary>
public sealed class RegistrationApplicationDetailDto
{
    public Guid Id { get; set; }
    public string ApplicationReference { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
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
    public string SectorName { get; set; } = string.Empty;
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
    public DateTime SubmittedAt { get; set; }
    public DateTime? ReviewStartedAt { get; set; }
    public DateTime? DecisionAt { get; set; }
    public IReadOnlyList<RegistrationInformationRequestDto> InformationRequests
        { get; set; } = [];
}
