using backend.Models.Common;

namespace backend.Models.Waste;

/// <summary>
/// Digital Material Passport (DMP).
///
/// Core Circular Economy concept.
///
/// Stores quality, composition,
/// traceability and environmental
/// information about a waste material.
///
/// Used by:
///
/// - Marketplace
/// - AI Matching Engine
/// - Circular Exchange
/// - Government Portal
/// - Sustainability Analytics
///
/// Material Passport creates confidence
/// for buyers evaluating industrial waste.
/// </summary>
public class MaterialPassport : AuditableEntity
{
    /// <summary>
    /// Linked inventory record.
    /// </summary>
    public Guid WasteInventoryId { get; set; }

    /// <summary>
    /// Waste inventory navigation.
    /// </summary>
    public WasteInventory WasteInventory { get; set; }
        = null!;

    /// <summary>
    /// Industrial process producing
    /// the waste material.
    ///
    /// Example:
    /// Blast Furnace Process
    /// Cement Kiln Process
    /// Sugar Refining Process
    /// </summary>
    public string SourceProcess { get; set; }
        = string.Empty;

    /// <summary>
    /// Chemical composition summary.
    /// </summary>
    public string Composition { get; set; }
        = string.Empty;

    /// <summary>
    /// Material purity percentage.
    ///
    /// Example:
    /// 95.5
    /// </summary>
    public decimal PurityPercentage { get; set; }

    /// <summary>
    /// Moisture percentage.
    /// </summary>
    public decimal MoisturePercentage { get; set; }

    /// <summary>
    /// Carbon footprint estimate.
    /// Unit:
    /// Kg CO₂ equivalent.
    /// </summary>
    public decimal? CarbonFootprint { get; set; }

    /// <summary>
    /// Environmental impact notes.
    /// </summary>
    public string? EnvironmentalImpact { get; set; }

    /// <summary>
    /// Recommended industrial use cases.
    ///
    /// Example:
    /// Cement Manufacturing,
    /// Road Construction
    /// </summary>
    public string? RecommendedUseCases { get; set; }

    /// <summary>
    /// Material handling instructions.
    /// </summary>
    public string? HandlingInstructions { get; set; }

    /// <summary>
    /// Storage requirements.
    /// </summary>
    public string? StorageRequirements { get; set; }

    /// <summary>
    /// Additional quality remarks.
    /// </summary>
    public string? Remarks { get; set; }
}
