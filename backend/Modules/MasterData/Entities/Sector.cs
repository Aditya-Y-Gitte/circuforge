using backend.Models.Common;
using backend.Models.Industries;

namespace backend.Models.Masters;

/// <summary>
/// Industry sector master maintained by Super Admin.
///
/// Examples:
/// - Steel
/// - Cement
/// - Chemical
/// - Sugar
/// - Power
/// </summary>
public class Sector : BaseEntity
{
    /// <summary>
    /// Unique sector name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Detailed sector description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Industries belonging to this sector.
    /// </summary>
    public ICollection<Industry> Industries
    { get; set; } = new List<Industry>();
}
