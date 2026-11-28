using backend.DTOs.Common;

namespace backend.DTOs.Compliance;

public class ComplianceCertificateDto
{
    public Guid Id { get; set; }
    public string CertificateNumber { get; set; } = string.Empty;
    public string CertificateName { get; set; } = string.Empty;
    public string IssuingAuthority { get; set; } = string.Empty;
    public string CertificateType { get; set; } = string.Empty;
    public DateOnly IssueDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int RenewalReminderDays { get; set; }
    public int DaysUntilExpiry { get; set; }
    public string? Remarks { get; set; }
}

public class CreateComplianceCertificateDto
{
    public string CertificateNumber { get; set; } = string.Empty;
    public string CertificateName { get; set; } = string.Empty;
    public string IssuingAuthority { get; set; } = string.Empty;
    public string CertificateType { get; set; } = string.Empty;
    public DateOnly IssueDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public int RenewalReminderDays { get; set; } = 30;
    public string? Remarks { get; set; }
}

public class UpdateComplianceCertificateDto : CreateComplianceCertificateDto { }

public class ComplianceCertificateSearchDto
{
    public string? SearchTerm { get; set; }
    public string? CertificateType { get; set; }
    public string? Status { get; set; }
    public bool? ExpiringWithinReminderPeriod { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class ComplianceCertificateListResponseDto :
    PaginationResponseDto<ComplianceCertificateDto> { }

public class ComplianceSubmissionDto
{
    public Guid Id { get; set; }
    public string SubmissionNumber { get; set; } = string.Empty;
    public string SubmissionTitle { get; set; } = string.Empty;
    public string SubmissionType { get; set; } = string.Empty;
    public DateOnly ReportingPeriodStart { get; set; }
    public DateOnly ReportingPeriodEnd { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

public class CreateComplianceSubmissionDto
{
    public string SubmissionTitle { get; set; } = string.Empty;
    public string SubmissionType { get; set; } = string.Empty;
    public DateOnly ReportingPeriodStart { get; set; }
    public DateOnly ReportingPeriodEnd { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public bool SubmitImmediately { get; set; }
    public string? Remarks { get; set; }
}

public class UpdateComplianceSubmissionDto : CreateComplianceSubmissionDto { }

public class ComplianceSubmissionSearchDto
{
    public string? SearchTerm { get; set; }
    public string? SubmissionType { get; set; }
    public string? Status { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class SubmitComplianceSubmissionDto
{
    public string? Remarks { get; set; }
}

public class ComplianceReviewDto
{
    public Guid Id { get; set; }
    public Guid ReviewerUserId { get; set; }
    public string ReviewerName { get; set; } = string.Empty;
    public DateTime ReviewDate { get; set; }
    public string ReviewStatus { get; set; } = string.Empty;
    public string Comments { get; set; } = string.Empty;
    public string RiskLevel { get; set; } = string.Empty;
}

public class CorrectiveActionDto
{
    public Guid Id { get; set; }
    public Guid ComplianceReviewId { get; set; }
    public string ActionNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public DateOnly? ResolvedDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string? ResolutionNotes { get; set; }
    public string? EvidenceFileUrl { get; set; }
}

public class CorrectiveActionSearchDto
{
    public string? Status { get; set; }
    public string? Severity { get; set; }
    public bool? OverdueOnly { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class UpdateCorrectiveActionDto
{
    public string Status { get; set; } = string.Empty;
    public string? ResolutionNotes { get; set; }
    public string? EvidenceFileUrl { get; set; }
}

public class SubmitCorrectiveActionResolutionDto
{
    public string ResolutionNotes { get; set; } = string.Empty;
    public string? EvidenceFileUrl { get; set; }
}

public class ComplianceSubmissionDetailsDto : ComplianceSubmissionDto
{
    public List<ComplianceReviewDto> Reviews { get; set; } = new();
    public List<CorrectiveActionDto> CorrectiveActions { get; set; } = new();
}

public class ComplianceSubmissionListResponseDto :
    PaginationResponseDto<ComplianceSubmissionDto> { }

public class CorrectiveActionListResponseDto :
    PaginationResponseDto<CorrectiveActionDto> { }
