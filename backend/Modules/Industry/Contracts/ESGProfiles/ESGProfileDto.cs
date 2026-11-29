namespace backend.DTOs.ESGProfiles;

/// <summary>
/// Represents an Environmental, Social, and Governance (ESG)
/// profile reported by an industry for a specific reporting year.
///
/// ESG profiles are used to track sustainability goals and actual
/// performance metrics such as waste recovery, renewable energy usage,
/// carbon reduction, and water recycling achievements.
///
/// This DTO is returned when ESG profile data is requested by clients.
/// </summary>
public class ESGProfileDto
{
    /// <summary>
    /// Unique identifier of the ESG profile.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Identifier of the industry to which this ESG profile belongs.
    /// </summary>
    public Guid IndustryId { get; set; }

    /// <summary>
    /// Financial or sustainability reporting year.
    /// Example: 2025.
    /// </summary>
    public int ReportingYear { get; set; }

    /// <summary>
    /// Target year for achieving net-zero carbon emissions.
    /// Example: 2035, 2040, or 2050.
    /// </summary>
    public int? NetZeroTargetYear { get; set; }

    /// <summary>
    /// Planned waste recovery percentage for the reporting year.
    /// Example: 80%.
    /// </summary>
    public decimal WasteRecoveryTarget { get; set; }

    /// <summary>
    /// Actual waste recovery percentage achieved during the year.
    /// Example: 74.5%.
    /// </summary>
    public decimal WasteRecoveryActual { get; set; }

    /// <summary>
    /// Planned carbon emission reduction percentage.
    /// Example: 25%.
    /// </summary>
    public decimal CarbonReductionTarget { get; set; }

    /// <summary>
    /// Actual carbon emission reduction percentage achieved.
    /// Example: 18.3%.
    /// </summary>
    public decimal CarbonReductionActual { get; set; }

    /// <summary>
    /// Planned renewable energy usage percentage.
    /// Example: 60%.
    /// </summary>
    public decimal RenewableEnergyTarget { get; set; }

    /// <summary>
    /// Actual renewable energy usage percentage achieved.
    /// Example: 52.7%.
    /// </summary>
    public decimal RenewableEnergyActual { get; set; }

    /// <summary>
    /// Planned water recycling percentage.
    /// Example: 75%.
    /// </summary>
    public decimal WaterRecyclingTarget { get; set; }

    /// <summary>
    /// Actual water recycling percentage achieved.
    /// Example: 69.8%.
    /// </summary>
    public decimal WaterRecyclingActual { get; set; }

    /// <summary>
    /// Additional sustainability notes, observations,
    /// achievements, or future improvement plans.
    /// </summary>
    public string? Remarks { get; set; }
}
