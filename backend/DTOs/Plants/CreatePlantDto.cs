using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.Plants;

/// <summary>Represents data needed to create a plant for the authenticated industry.</summary>
public class CreatePlantDto
{
    /// <summary>Gets or sets the plant name.</summary>
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
    /// <summary>Gets or sets the unique plant code.</summary>
    [Required]
    [StringLength(100)]
    public string PlantCode { get; set; } = string.Empty;
    /// <summary>Gets or sets the plant classification.</summary>
    [Required]
    [StringLength(100)]
    public string PlantType { get; set; } = string.Empty;
    /// <summary>Gets or sets the physical address.</summary>
    [Required]
    [StringLength(1000)]
    public string Address { get; set; } = string.Empty;
    /// <summary>Gets or sets the optional geographic location.</summary>
    public Guid? LocationId { get; set; }
    /// <summary>Gets or sets annual capacity, which must be greater than zero.</summary>
    [Range(0.01, double.MaxValue)]
    public decimal AnnualCapacity { get; set; }
    /// <summary>Gets or sets employee count, which cannot be negative.</summary>
    [Range(0, int.MaxValue)]
    public int EmployeeCount { get; set; }
    /// <summary>Gets or sets optional latitude from -90 through 90.</summary>
    [Range(-90, 90)]
    public decimal? Latitude { get; set; }
    /// <summary>Gets or sets optional longitude from -180 through 180.</summary>
    [Range(-180, 180)]
    public decimal? Longitude { get; set; }
    /// <summary>Gets or sets whether the plant should become primary.</summary>
    public bool IsPrimary { get; set; }
}
