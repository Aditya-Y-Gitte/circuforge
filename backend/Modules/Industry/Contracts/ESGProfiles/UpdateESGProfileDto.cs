using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.ESGProfiles;

/// <summary>
/// DTO used to update an existing ESG profile.
///
/// Industry association cannot be changed during update.
/// Only sustainability metrics and reporting information
/// can be modified.
/// </summary>
public class UpdateESGProfileDto
{
    /// <summary>
    /// Reporting year for ESG metrics.
    /// </summary>
    [Required]
    [Range(2000, 2100)]
    public int ReportingYear { get; set; }

    /// <summary>
    /// Year target for achieving net-zero emissions.
    /// </summary>
    [Range(2000, 2100)]
    public int? NetZeroTargetYear { get; set; }

    /// <summary>
    /// Planned waste recovery percentage.
    /// </summary>
    [Range(0, 100)]
    public decimal WasteRecoveryTarget { get; set; }

    /// <summary>
    /// Actual waste recovery percentage achieved.
    /// </summary>
    [Range(0, 100)]
    public decimal WasteRecoveryActual { get; set; }

    /// <summary>
    /// Planned carbon reduction percentage.
    /// </summary>
    [Range(0, 100)]
    public decimal CarbonReductionTarget { get; set; }

    /// <summary>
    /// Actual carbon reduction percentage achieved.
    /// </summary>
    [Range(0, 100)]
    public decimal CarbonReductionActual { get; set; }

    /// <summary>
    /// Planned renewable energy usage percentage.
    /// </summary>
    [Range(0, 100)]
    public decimal RenewableEnergyTarget { get; set; }

    /// <summary>
    /// Actual renewable energy usage percentage achieved.
    /// </summary>
    [Range(0, 100)]
    public decimal RenewableEnergyActual { get; set; }

    /// <summary>
    /// Planned water recycling percentage.
    /// </summary>
    [Range(0, 100)]
    public decimal WaterRecyclingTarget { get; set; }

    /// <summary>
    /// Actual water recycling percentage achieved.
    /// </summary>
    [Range(0, 100)]
    public decimal WaterRecyclingActual { get; set; }

    /// <summary>
    /// Additional comments, sustainability notes,
    /// audit observations, or improvement actions.
    /// </summary>
    [MaxLength(2000)]
    public string? Remarks { get; set; }
}
