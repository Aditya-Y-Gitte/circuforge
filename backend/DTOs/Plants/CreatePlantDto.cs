namespace backend.DTOs.Plants;

/// <summary>Represents data needed to create a plant for the authenticated industry.</summary>
public class CreatePlantDto
{
    /// <summary>Gets or sets the plant name.</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>Gets or sets the unique plant code.</summary>
    public string PlantCode { get; set; } = string.Empty;
    /// <summary>Gets or sets the plant classification.</summary>
    public string PlantType { get; set; } = string.Empty;
    /// <summary>Gets or sets the physical address.</summary>
    public string Address { get; set; } = string.Empty;
    /// <summary>Gets or sets the optional geographic location.</summary>
    public Guid? LocationId { get; set; }
    /// <summary>Gets or sets annual capacity, which must be greater than zero.</summary>
    public decimal AnnualCapacity { get; set; }
    /// <summary>Gets or sets employee count, which cannot be negative.</summary>
    public int EmployeeCount { get; set; }
    /// <summary>Gets or sets optional latitude from -90 through 90.</summary>
    public decimal? Latitude { get; set; }
    /// <summary>Gets or sets optional longitude from -180 through 180.</summary>
    public decimal? Longitude { get; set; }
    /// <summary>Gets or sets whether the plant should become primary.</summary>
    public bool IsPrimary { get; set; }
}
