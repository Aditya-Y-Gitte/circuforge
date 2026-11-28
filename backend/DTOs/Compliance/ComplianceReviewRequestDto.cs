namespace backend.DTOs.Government.Compliance;

/// <summary>Government review of a specific compliance submission.</summary>
public class ComplianceReviewRequestDto
{
    public Guid ComplianceSubmissionId { get; set; }
    public string ReviewStatus { get; set; } = string.Empty;
    public string RiskLevel { get; set; } = "Low";
    public string AuthorityRemarks { get; set; } = string.Empty;
}
