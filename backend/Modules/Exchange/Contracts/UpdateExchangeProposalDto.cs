namespace backend.DTOs.Exchange;

/// <summary>Defines an accept, reject, or withdraw proposal response.</summary>
public class UpdateExchangeProposalDto
{
    public string Action { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
