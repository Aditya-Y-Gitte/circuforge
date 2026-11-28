namespace backend.DTOs.Plants;

/// <summary>Represents data an industry user may use to update an owned plant.</summary>
public class UpdatePlantDto
{
    /// <summary>Gets or sets the updated name.</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>Gets or sets the updated plant classification.</summary>
    public string PlantType { get; set; } = string.Empty;
    /// <summary>Gets or sets the updated address.</summary>
    public string Address { get; set; } = string.Empty;
    /// <summary>Gets or sets the optional geographic location.</summary>
    public Guid? LocationId { get; set; }
    /// <summary>Gets or sets annual capacity, which must be greater than zero.</summary>
    public decimal AnnualCapacity { get; set; }
    /// <summary>Gets or sets employee count, which cannot be negative.</summary>
    public int EmployeeCount { get; set; }
    /// <summary>Gets or sets optional latitude.</summary>
    public decimal? Latitude { get; set; }
    /// <summary>Gets or sets optional longitude.</summary>
    public decimal? Longitude { get; set; }
    /// <summary>Gets or sets whether the plant should be primary.</summary>
    public bool IsPrimary { get; set; }
    /// <summary>Gets or sets Active, Inactive, Maintenance, or Closed.</summary>
    public string Status { get; set; } = string.Empty;
}
