
namespace backend.DTOs.Government.Compliance;

public class ComplianceAnalyticsResponseDto
{
    public ComplianceMetricsDto Metrics { get; set; }
        = new();

    public List<SectorComplianceDto> SectorCompliance { get; set; }
        = new();

    public List<StateComplianceDto> StateCompliance { get; set; }
        = new();

    public List<ViolationCategoryDto> ViolationCategories { get; set; }
        = new();

    public List<IndustryComplianceDto> IndustryComplianceRecords { get; set; }
        = new();

    public List<ViolationDto> RecentViolations { get; set; }
        = new();

    public List<AuditScheduleDto> UpcomingAudits { get; set; }
        = new();
}

public class ComplianceMetricsDto
{
    public decimal OverallCompliancePercentage { get; set; }

    public int CompliantIndustries { get; set; }

    public int OpenViolations { get; set; }

    public int PendingAudits { get; set; }
}

public class SectorComplianceDto
{
    public string SectorName { get; set; }
        = string.Empty;

    public decimal CompliancePercentage { get; set; }
}

public class StateComplianceDto
{
    public string StateCode { get; set; }
        = string.Empty;

    public string StateName { get; set; }
        = string.Empty;

    public decimal CompliancePercentage { get; set; }
}

public class ViolationCategoryDto
{
    public string CategoryName { get; set; }
        = string.Empty;

    public decimal Percentage { get; set; }
}

public class IndustryComplianceDto
{
    public Guid IndustryId { get; set; }

    public string IndustryName { get; set; }
        = string.Empty;

    public string RegistrationId { get; set; }
        = string.Empty;

    public string SectorName { get; set; }
        = string.Empty;

    public string State { get; set; }
        = string.Empty;

    public decimal ComplianceScore { get; set; }

    public int OpenIssues { get; set; }

    public DateTime LastFilingDate { get; set; }

    public string ComplianceStatus { get; set; }
        = string.Empty;

    public string RiskLevel { get; set; }
        = string.Empty;

    public DateTime NextAuditDate { get; set; }

    public string CorrectiveAction { get; set; }
        = string.Empty;
}

public class ViolationDto
{
    public Guid Id { get; set; }

    public string IndustryName { get; set; }
        = string.Empty;

    public string ViolationTitle { get; set; }
        = string.Empty;

    public string Description { get; set; }
        = string.Empty;

    public string RiskLevel { get; set; }
        = string.Empty;

    public string Status { get; set; }
        = string.Empty;

    public DateTime ReportedOn { get; set; }
}

public class AuditScheduleDto
{
    public Guid Id { get; set; }

    public string IndustryName { get; set; }
        = string.Empty;

    public string AuditType { get; set; }
        = string.Empty;

    public DateTime AuditDate { get; set; }

    public string State { get; set; }
        = string.Empty;
}

public class ComplianceReviewRequestDto
{
    public Guid IndustryId { get; set; }

    public string AuthorityRemarks { get; set; }
        = string.Empty;
}

public class SendComplianceNoticeRequestDto
{
    public Guid IndustryId { get; set; }

    public string NoticeMessage { get; set; }
        = string.Empty;
}