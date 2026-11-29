using backend.Models.Common;

namespace backend.Models.Masters;

/// <summary>
/// Unit of Measurement master.
///
/// Managed by Super Admin.
///
/// Examples:
/// T
/// Kg
/// KL
/// MT
/// Units
/// </summary>
public class Unit : BaseEntity
{
    /// <summary>
    /// Unit Code.
    ///
    /// Example:
    /// T
    /// Kg
    /// KL
    /// </summary>
    public string Code { get; set; }
        = string.Empty;

    /// <summary>
    /// Unit Name.
    ///
    /// Example:
    /// Tonnes
    /// Kilograms
    /// Kilolitres
    /// </summary>
    public string Name { get; set; }
        = string.Empty;

    /// <summary>
    /// Optional abbreviation.
    /// </summary>
    public string? Symbol { get; set; }

    /// <summary>
    /// Indicates active unit.
    /// </summary>
    public bool IsActive { get; set; }
        = true;
}
