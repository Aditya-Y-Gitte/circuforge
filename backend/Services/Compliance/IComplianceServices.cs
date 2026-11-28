using backend.DTOs.Compliance;

namespace backend.Services.Compliance;

public interface IComplianceCertificateService
{
    Task<ComplianceCertificateListResponseDto> GetCurrentIndustryCertificatesAsync(
        ComplianceCertificateSearchDto request);
    Task<ComplianceCertificateDto> CreateAsync(CreateComplianceCertificateDto dto);
    Task<ComplianceCertificateDto> UpdateAsync(
        Guid certificateId,
        UpdateComplianceCertificateDto dto);
}

public interface IComplianceSubmissionService
{
    Task<ComplianceSubmissionListResponseDto> GetCurrentIndustrySubmissionsAsync(
        ComplianceSubmissionSearchDto request);
    Task<ComplianceSubmissionDto> CreateAsync(CreateComplianceSubmissionDto dto);
    Task<ComplianceSubmissionDto> UpdateAsync(
        Guid submissionId,
        UpdateComplianceSubmissionDto dto);
    Task<ComplianceSubmissionDto> SubmitAsync(
        Guid submissionId,
        SubmitComplianceSubmissionDto dto);
    Task<ComplianceSubmissionDetailsDto> GetDetailsAsync(Guid submissionId);
}

public interface ICorrectiveActionService
{
    Task<CorrectiveActionListResponseDto> GetCurrentIndustryActionsAsync(
        CorrectiveActionSearchDto request);
    Task<CorrectiveActionDto> UpdateAsync(
        Guid actionId,
        UpdateCorrectiveActionDto dto);
    Task<CorrectiveActionDto> SubmitResolutionAsync(
        Guid actionId,
        SubmitCorrectiveActionResolutionDto dto);
}
