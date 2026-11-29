using backend.Models.Common;

namespace backend.Models.Industries;

/// <summary>
/// Environmental, Social and Governance profile.
///
/// Used for:
/// - ESG Reporting
/// - Sustainability Tracking
/// - Circular Economy Analytics
/// - Government Reviews
///
/// Industries may maintain yearly ESG targets.
/// </summary>
public class ESGProfile : AuditableEntity
{
    /// <summary>
    /// Parent Industry.
    /// </summary>
    public Guid IndustryId { get; set; }

    /// <summary>
    /// Industry navigation.
    /// </summary>
    public Industry Industry { get; set; }
        = null!;

    /// <summary>
    /// Reporting year.
    ///
    /// Example:
    /// 2026
    /// </summary>
    public int ReportingYear { get; set; }

    /// <summary>
    /// Net-zero target year.
    ///
    /// Example:
    /// 2045
    /// </summary>
    public int? NetZeroTargetYear { get; set; }

    /// <summary>
    /// Waste recovery target percentage.
    /// </summary>
    public decimal WasteRecoveryTarget { get; set; }

    /// <summary>
    /// Current achieved waste recovery.
    /// </summary>
    public decimal WasteRecoveryActual { get; set; }

    /// <summary>
    /// Carbon reduction target percentage.
    /// </summary>
    public decimal CarbonReductionTarget { get; set; }

    /// <summary>
    /// Current carbon reduction achievement.
    /// </summary>
    public decimal CarbonReductionActual { get; set; }

    /// <summary>
    /// Renewable energy target percentage.
    /// </summary>
    public decimal RenewableEnergyTarget { get; set; }

    /// <summary>
    /// Current renewable energy achievement.
    /// </summary>
    public decimal RenewableEnergyActual { get; set; }

    /// <summary>
    /// Water recycling target percentage.
    /// </summary>
    public decimal WaterRecyclingTarget { get; set; }

    /// <summary>
    /// Current water recycling achievement.
    /// </summary>
    public decimal WaterRecyclingActual { get; set; }

    /// <summary>
    /// ESG notes and future commitments.
    /// </summary>
    public string? Remarks { get; set; }
}
