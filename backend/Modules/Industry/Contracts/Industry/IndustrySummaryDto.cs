namespace backend.DTOs.Industry;

/// <summary>
/// Lightweight industry DTO used in
/// dropdowns, cards, reports, and
/// dashboard widgets.
/// </summary>
public class IndustrySummaryDto
{
    /// <summary>
    /// Industry identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Company name.
    /// </summary>
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>
    /// Sector name.
    /// </summary>
    public string SectorName { get; set; } = string.Empty;

    /// <summary>
    /// Current registration status.
    /// </summary>
    public string Status { get; set; } = string.Empty;
}
