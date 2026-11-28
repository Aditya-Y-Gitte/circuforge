namespace backend.DTOs.Plants;

/// <summary>Represents an industry plant returned to clients.</summary>
public class PlantDto
{
    /// <summary>Gets or sets the plant identifier.</summary>
    public Guid Id { get; set; }
    /// <summary>Gets or sets the owning industry identifier.</summary>
    public Guid IndustryId { get; set; }
    /// <summary>Gets or sets the plant name.</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>Gets or sets the unique plant code.</summary>
    public string PlantCode { get; set; } = string.Empty;
    /// <summary>Gets or sets the plant classification.</summary>
    public string PlantType { get; set; } = string.Empty;
    /// <summary>Gets or sets the plant address.</summary>
    public string Address { get; set; } = string.Empty;
    /// <summary>Gets or sets the optional geographic location identifier.</summary>
    public Guid? LocationId { get; set; }
    /// <summary>Gets or sets the facility state, when its location is known.</summary>
    public string State { get; set; } = "Unspecified";
    /// <summary>Gets or sets the optional latitude.</summary>
    public decimal? Latitude { get; set; }
    /// <summary>Gets or sets the optional longitude.</summary>
    public decimal? Longitude { get; set; }
    /// <summary>Gets or sets the annual capacity.</summary>
    public decimal AnnualCapacity { get; set; }
    /// <summary>Gets or sets the employee count.</summary>
    public int EmployeeCount { get; set; }
    /// <summary>Gets or sets whether the plant is primary.</summary>
    public bool IsPrimary { get; set; }
    /// <summary>Gets or sets the operational status.</summary>
    public string Status { get; set; } = string.Empty;
    /// <summary>Gets or sets whether the facility is government verified.</summary>
    public bool IsVerified { get; set; }
    /// <summary>Gets or sets the facility verification timestamp.</summary>
    public DateTime? VerifiedAt { get; set; }
}
