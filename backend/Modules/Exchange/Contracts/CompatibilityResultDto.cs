namespace backend.DTOs.Exchange;
/// <summary>Represents compatibility based on an existing persisted exchange match.</summary>
public class CompatibilityResultDto
{
    public decimal CompatibilityScore { get; set; }
    public string Recommendation { get; set; } = string.Empty;
    public List<string> Conditions { get; set; } = new();
    public Guid EvidenceMatchId { get; set; }
    public string EvidenceBasis { get; set; } = string.Empty;
}
