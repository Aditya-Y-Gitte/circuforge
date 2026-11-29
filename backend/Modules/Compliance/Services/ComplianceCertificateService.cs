using backend.Data;
using backend.DTOs.Compliance;
using backend.Models.Compliance;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Compliance;

public class ComplianceCertificateService : IComplianceCertificateService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ComplianceCertificateService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<ComplianceCertificateListResponseDto>
        GetCurrentIndustryCertificatesAsync(
            ComplianceCertificateSearchDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ComplianceValidation.ValidatePaging(request.PageNumber, request.PageSize);
        var industryId = ComplianceValidation.GetIndustryId(_currentUser);
        var today = DateOnly.FromDateTime(_clock.UtcNow);
        var query = _db.ComplianceCertificates.AsNoTracking()
            .Where(x => x.IndustryId == industryId && !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var pattern = $"%{request.SearchTerm.Trim()}%";
            query = query.Where(x =>
                EF.Functions.ILike(x.CertificateName, pattern) ||
                EF.Functions.ILike(x.CertificateNumber, pattern) ||
                EF.Functions.ILike(x.IssuingAuthority, pattern));
        }
        if (!string.IsNullOrWhiteSpace(request.CertificateType))
            query = query.Where(x => EF.Functions.ILike(x.CertificateType, request.CertificateType.Trim()));
        if (request.ExpiringWithinReminderPeriod == true)
            query = query.Where(x => x.ExpiryDate >= today &&
                x.ExpiryDate <= today.AddDays(x.RenewalReminderDays));

        var total = await query.CountAsync();
        var entities = await query.OrderBy(x => x.ExpiryDate)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize).ToListAsync();
        var items = entities.Select(x => Map(x, today)).ToList();
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            items = items.Where(x => string.Equals(
                x.Status, request.Status.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        }
        return new ComplianceCertificateListResponseDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = total,
            TotalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)request.PageSize)
        };
    }

    public async Task<ComplianceCertificateDto> CreateAsync(
        CreateComplianceCertificateDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ComplianceValidation.ValidateCertificate(dto);
        var industryId = ComplianceValidation.GetIndustryId(_currentUser);
        var number = dto.CertificateNumber.Trim();
        if (await _db.ComplianceCertificates.AsNoTracking().AnyAsync(x =>
            x.IndustryId == industryId && !x.IsDeleted &&
            EF.Functions.ILike(x.CertificateNumber, number)))
            throw new InvalidOperationException("Certificate number already exists for the industry.");
        var certificate = new ComplianceCertificate
        {
            Id = Guid.NewGuid(), IndustryId = industryId,
            CertificateNumber = number,
            CertificateName = dto.CertificateName.Trim(),
            IssuingAuthority = dto.IssuingAuthority.Trim(),
            CertificateType = dto.CertificateType.Trim(),
            IssueDate = dto.IssueDate, ExpiryDate = dto.ExpiryDate,
            FileUrl = dto.FileUrl.Trim(), FileType = dto.FileType.Trim(),
            Status = "Valid", RenewalReminderDays = dto.RenewalReminderDays,
            Remarks = ComplianceValidation.Optional(dto.Remarks),
            CreatedAt = _clock.UtcNow, CreatedByUserId = _currentUser.UserId
        };
        await _db.ComplianceCertificates.AddAsync(certificate);
        await _db.SaveChangesAsync();
        return Map(certificate, DateOnly.FromDateTime(_clock.UtcNow));
    }

    public async Task<ComplianceCertificateDto> UpdateAsync(
        Guid certificateId,
        UpdateComplianceCertificateDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ComplianceValidation.ValidateCertificate(dto);
        var industryId = ComplianceValidation.GetIndustryId(_currentUser);
        var certificate = await _db.ComplianceCertificates.FirstOrDefaultAsync(x =>
            x.Id == certificateId && x.IndustryId == industryId && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Certificate was not found for the current industry.");
        if (await _db.ComplianceCertificates.AsNoTracking().AnyAsync(x =>
            x.Id != certificateId && x.IndustryId == industryId && !x.IsDeleted &&
            EF.Functions.ILike(x.CertificateNumber, dto.CertificateNumber.Trim())))
            throw new InvalidOperationException("Certificate number already exists for the industry.");
        certificate.CertificateNumber = dto.CertificateNumber.Trim();
        certificate.CertificateName = dto.CertificateName.Trim();
        certificate.IssuingAuthority = dto.IssuingAuthority.Trim();
        certificate.CertificateType = dto.CertificateType.Trim();
        certificate.IssueDate = dto.IssueDate;
        certificate.ExpiryDate = dto.ExpiryDate;
        certificate.FileUrl = dto.FileUrl.Trim();
        certificate.FileType = dto.FileType.Trim();
        certificate.RenewalReminderDays = dto.RenewalReminderDays;
        certificate.Remarks = ComplianceValidation.Optional(dto.Remarks);
        certificate.UpdatedAt = _clock.UtcNow;
        certificate.UpdatedByUserId = _currentUser.UserId;
        await _db.SaveChangesAsync();
        return Map(certificate, DateOnly.FromDateTime(_clock.UtcNow));
    }

    private static ComplianceCertificateDto Map(
        ComplianceCertificate x,
        DateOnly today)
    {
        var days = x.ExpiryDate.DayNumber - today.DayNumber;
        var status = x.Status is "Revoked" or "Suspended"
            ? x.Status
            : days < 0 ? "Expired"
            : days <= x.RenewalReminderDays ? "ExpiringSoon"
            : "Valid";
        return new ComplianceCertificateDto
        {
            Id = x.Id, CertificateNumber = x.CertificateNumber,
            CertificateName = x.CertificateName,
            IssuingAuthority = x.IssuingAuthority,
            CertificateType = x.CertificateType,
            IssueDate = x.IssueDate, ExpiryDate = x.ExpiryDate,
            FileUrl = x.FileUrl, FileType = x.FileType,
            Status = status, RenewalReminderDays = x.RenewalReminderDays,
            DaysUntilExpiry = days, Remarks = x.Remarks
        };
    }
}
