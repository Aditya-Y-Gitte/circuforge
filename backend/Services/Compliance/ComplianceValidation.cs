using backend.DTOs.Compliance;
using backend.Services.Infrastructure;

namespace backend.Services.Compliance;

internal static class ComplianceValidation
{
    public static Guid GetIndustryId(ICurrentUserService currentUser)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.IndustryId is not Guid id || id == Guid.Empty)
            throw new UnauthorizedAccessException(
                "Current user is not associated with an industry.");
        return id;
    }

    public static void ValidatePaging(int pageNumber, int pageSize)
    {
        if (pageNumber < 1) throw new ArgumentOutOfRangeException(nameof(pageNumber));
        if (pageSize is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(pageSize));
    }

    public static void ValidateCertificate(CreateComplianceCertificateDto dto)
    {
        Require(dto.CertificateNumber, nameof(dto.CertificateNumber));
        Require(dto.CertificateName, nameof(dto.CertificateName));
        Require(dto.IssuingAuthority, nameof(dto.IssuingAuthority));
        Require(dto.CertificateType, nameof(dto.CertificateType));
        Require(dto.FileUrl, nameof(dto.FileUrl));
        Require(dto.FileType, nameof(dto.FileType));
        if (dto.ExpiryDate <= dto.IssueDate)
            throw new ArgumentException("Expiry date must follow issue date.");
        if (dto.RenewalReminderDays is < 0 or > 365)
            throw new ArgumentOutOfRangeException(nameof(dto.RenewalReminderDays));
    }

    public static void ValidateReportingPeriod(DateOnly start, DateOnly end)
    {
        if (end < start) throw new ArgumentException(
            "Reporting-period end cannot precede its start.");
    }

    public static void Require(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} is required.", name);
    }

    public static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
