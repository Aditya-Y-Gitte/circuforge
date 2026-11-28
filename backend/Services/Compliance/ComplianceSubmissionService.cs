using backend.Data;
using backend.DTOs.Compliance;
using backend.Models.Compliance;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Compliance;

public class ComplianceSubmissionService : IComplianceSubmissionService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ComplianceSubmissionService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<ComplianceSubmissionListResponseDto>
        GetCurrentIndustrySubmissionsAsync(ComplianceSubmissionSearchDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ComplianceValidation.ValidatePaging(request.PageNumber, request.PageSize);
        var industryId = ComplianceValidation.GetIndustryId(_currentUser);
        var query = _db.ComplianceSubmissions.AsNoTracking()
            .Where(x => x.IndustryId == industryId && !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(request.Status))
            query = query.Where(x => EF.Functions.ILike(x.Status, request.Status.Trim()));
        if (!string.IsNullOrWhiteSpace(request.SubmissionType))
            query = query.Where(x => EF.Functions.ILike(x.SubmissionType, request.SubmissionType.Trim()));
        if (request.FromDate.HasValue)
            query = query.Where(x => x.ReportingPeriodStart >= request.FromDate.Value);
        if (request.ToDate.HasValue)
            query = query.Where(x => x.ReportingPeriodEnd <= request.ToDate.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var pattern = $"%{request.SearchTerm.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.SubmissionNumber, pattern) ||
                EF.Functions.ILike(x.SubmissionTitle, pattern));
        }
        var total = await query.CountAsync();
        var entities = await query.OrderByDescending(x => x.CreatedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize).ToListAsync();
        var items = entities.Select(Map).ToList();
        return new ComplianceSubmissionListResponseDto
        {
            Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize,
            TotalRecords = total,
            TotalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)request.PageSize)
        };
    }

    public async Task<ComplianceSubmissionDto> CreateAsync(CreateComplianceSubmissionDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        Validate(dto);
        var industryId = ComplianceValidation.GetIndustryId(_currentUser);
        var now = _clock.UtcNow;
        var submission = new ComplianceSubmission
        {
            Id = Guid.NewGuid(), IndustryId = industryId,
            SubmissionNumber = $"SUB-{now:yyyyMMddHHmmssfff}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            SubmissionTitle = dto.SubmissionTitle.Trim(),
            SubmissionType = dto.SubmissionType.Trim(),
            ReportingPeriodStart = dto.ReportingPeriodStart,
            ReportingPeriodEnd = dto.ReportingPeriodEnd,
            FileUrl = dto.FileUrl.Trim(),
            SubmittedAt = dto.SubmitImmediately ? now : default,
            Status = dto.SubmitImmediately ? "Submitted" : "Draft",
            Remarks = ComplianceValidation.Optional(dto.Remarks),
            CreatedAt = now, CreatedByUserId = _currentUser.UserId
        };
        await _db.ComplianceSubmissions.AddAsync(submission);
        await _db.SaveChangesAsync();
        return Map(submission);
    }

    public async Task<ComplianceSubmissionDto> UpdateAsync(
        Guid submissionId,
        UpdateComplianceSubmissionDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        Validate(dto);
        var submission = await Owned(submissionId);
        if (submission.Status is not ("Draft" or "ReturnedForCorrection"))
            throw new InvalidOperationException(
                "Only Draft or ReturnedForCorrection submissions can be edited.");
        submission.SubmissionTitle = dto.SubmissionTitle.Trim();
        submission.SubmissionType = dto.SubmissionType.Trim();
        submission.ReportingPeriodStart = dto.ReportingPeriodStart;
        submission.ReportingPeriodEnd = dto.ReportingPeriodEnd;
        submission.FileUrl = dto.FileUrl.Trim();
        submission.Remarks = ComplianceValidation.Optional(dto.Remarks);
        submission.UpdatedAt = _clock.UtcNow;
        submission.UpdatedByUserId = _currentUser.UserId;
        await _db.SaveChangesAsync();
        return Map(submission);
    }

    public async Task<ComplianceSubmissionDto> SubmitAsync(
        Guid submissionId,
        SubmitComplianceSubmissionDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var submission = await Owned(submissionId);
        if (submission.Status is not ("Draft" or "ReturnedForCorrection"))
            throw new InvalidOperationException("Submission cannot be submitted in its current state.");
        submission.Status = "Submitted";
        submission.SubmittedAt = _clock.UtcNow;
        submission.Remarks = ComplianceValidation.Optional(dto.Remarks) ?? submission.Remarks;
        submission.UpdatedAt = _clock.UtcNow;
        submission.UpdatedByUserId = _currentUser.UserId;
        await _db.SaveChangesAsync();
        return Map(submission);
    }

    public async Task<ComplianceSubmissionDetailsDto> GetDetailsAsync(Guid submissionId)
    {
        var submission = await Owned(submissionId, false);
        var result = new ComplianceSubmissionDetailsDto
        {
            Id = submission.Id, SubmissionNumber = submission.SubmissionNumber,
            SubmissionTitle = submission.SubmissionTitle,
            SubmissionType = submission.SubmissionType,
            ReportingPeriodStart = submission.ReportingPeriodStart,
            ReportingPeriodEnd = submission.ReportingPeriodEnd,
            FileUrl = submission.FileUrl, SubmittedAt = submission.SubmittedAt,
            Status = submission.Status, Remarks = submission.Remarks
        };
        result.Reviews = await _db.ComplianceReviews.AsNoTracking()
            .Where(x => x.ComplianceSubmissionId == submissionId && !x.IsDeleted)
            .OrderByDescending(x => x.ReviewDate)
            .Select(x => new ComplianceReviewDto
            {
                Id = x.Id, ReviewerUserId = x.ReviewerUserId,
                ReviewerName = x.Reviewer.FirstName + " " + x.Reviewer.LastName,
                ReviewDate = x.ReviewDate, ReviewStatus = x.ReviewStatus,
                Comments = x.Comments, RiskLevel = x.RiskLevel
            }).ToListAsync();
        result.CorrectiveActions = await _db.CorrectiveActions.AsNoTracking()
            .Where(x => x.ComplianceReview.ComplianceSubmissionId == submissionId && !x.IsDeleted)
            .OrderBy(x => x.DueDate).Select(x => CorrectiveActionService.Project(x, DateOnly.FromDateTime(_clock.UtcNow))).ToListAsync();
        return result;
    }

    private async Task<ComplianceSubmission> Owned(Guid id, bool tracking = true)
    {
        var industryId = ComplianceValidation.GetIndustryId(_currentUser);
        var query = tracking ? _db.ComplianceSubmissions : _db.ComplianceSubmissions.AsNoTracking();
        return await query.FirstOrDefaultAsync(x => x.Id == id && x.IndustryId == industryId && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Submission was not found for the current industry.");
    }

    private static void Validate(CreateComplianceSubmissionDto dto)
    {
        ComplianceValidation.Require(dto.SubmissionTitle, nameof(dto.SubmissionTitle));
        ComplianceValidation.Require(dto.SubmissionType, nameof(dto.SubmissionType));
        ComplianceValidation.Require(dto.FileUrl, nameof(dto.FileUrl));
        ComplianceValidation.ValidateReportingPeriod(dto.ReportingPeriodStart, dto.ReportingPeriodEnd);
    }

    private static ComplianceSubmissionDto Map(ComplianceSubmission x) => MapExpression(x);
    private static ComplianceSubmissionDto MapExpression(ComplianceSubmission x) => new()
    {
        Id = x.Id, SubmissionNumber = x.SubmissionNumber,
        SubmissionTitle = x.SubmissionTitle, SubmissionType = x.SubmissionType,
        ReportingPeriodStart = x.ReportingPeriodStart,
        ReportingPeriodEnd = x.ReportingPeriodEnd,
        FileUrl = x.FileUrl, SubmittedAt = x.SubmittedAt,
        Status = x.Status, Remarks = x.Remarks
    };
}
