
namespace backend.Models.Government;


public class ComplianceNotice
{
    public Guid Id { get; set; }

    public Guid IndustryId { get; set; }

    public Guid IssuedByUserId { get; set; }

    public string NoticeMessage { get; set; }
        = string.Empty;

    public string Status { get; set; }
        = string.Empty;

    public DateTime IssuedOn { get; set; }

    public DateTime? ResolvedOn { get; set; }
}

public class ComplianceViolation
{
    public Guid Id { get; set; }

    public Guid IndustryId { get; set; }

    public string ViolationTitle { get; set; }
        = string.Empty;

    public string Description { get; set; }
        = string.Empty;

    public string RiskLevel { get; set; }
        = string.Empty;

    public string Status { get; set; }
        = string.Empty;

    public DateTime ReportedOn { get; set; }

    public DateTime? ResolvedOn { get; set; }
}

public class ComplianceAudit
{
    public Guid Id { get; set; }

    public Guid IndustryId { get; set; }

    public string AuditType { get; set; }
        = string.Empty;

    public DateTime AuditDate { get; set; }

    public string Status { get; set; }
        = string.Empty;

    public string AuditorRemarks { get; set; }
        = string.Empty;
}
