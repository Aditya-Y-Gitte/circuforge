using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.Plants;

/// <summary>Represents data an industry user may use to update an owned plant.</summary>
public class UpdatePlantDto
{
    /// <summary>Gets or sets the updated name.</summary>
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
    /// <summary>Gets or sets the updated plant classification.</summary>
    [Required]
    [StringLength(100)]
    public string PlantType { get; set; } = string.Empty;
    /// <summary>Gets or sets the updated address.</summary>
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
    /// <summary>Gets or sets optional latitude.</summary>
    [Range(-90, 90)]
    public decimal? Latitude { get; set; }
    /// <summary>Gets or sets optional longitude.</summary>
    [Range(-180, 180)]
    public decimal? Longitude { get; set; }
    /// <summary>Gets or sets whether the plant should be primary.</summary>
    public bool IsPrimary { get; set; }
    /// <summary>Gets or sets Active, Inactive, Maintenance, or Closed.</summary>
    [Required]
    [StringLength(30)]
    public string Status { get; set; } = string.Empty;
}
