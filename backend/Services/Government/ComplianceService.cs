using backend.Data;
using backend.DTOs.Government.Compliance;
using backend.Enums;
using backend.Models.Audit;
using backend.Models.Compliance;
using backend.Models.Government;
using backend.Models.Notifications;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Government;

public sealed class ComplianceService : IComplianceService
{
    private static readonly string[] ReviewStatuses = { "Approved", "Rejected", "ClarificationRequired", "CorrectiveActionRequired" };
    private static readonly string[] RiskLevels = { "Low", "Medium", "High", "Critical" };
    private readonly ApplicationDbContext _db;
    private readonly IGovernmentAccessGuard _guard;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ComplianceService(ApplicationDbContext db, IGovernmentAccessGuard guard, ICurrentUserService currentUser, IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _guard = guard ?? throw new ArgumentNullException(nameof(guard));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<ComplianceAnalyticsResponseDto> GetComplianceDashboardAsync()
    {
        _guard.RequireGovernmentUser();
        var industries = await _db.Industries.AsNoTracking().Where(x => !x.IsDeleted)
            .Select(x => new { x.Id, x.CompanyName, x.RegistrationId, SectorName = x.Sector.Name }).ToListAsync();

        var rows = new List<IndustryComplianceDto>();
        foreach (var industry in industries)
        {
            var reviewed = await _db.ComplianceSubmissions.AsNoTracking().CountAsync(x => !x.IsDeleted && x.IndustryId == industry.Id && x.Status != "Draft" && x.Status != "Submitted");
            var approved = await _db.ComplianceSubmissions.AsNoTracking().CountAsync(x => !x.IsDeleted && x.IndustryId == industry.Id && x.Status == "Approved");
            var openIssues = await _db.CorrectiveActions.AsNoTracking().CountAsync(x => !x.IsDeleted && x.Status != "Closed" && x.ComplianceReview.ComplianceSubmission.IndustryId == industry.Id);
            var latest = await _db.ComplianceSubmissions.AsNoTracking().Where(x => !x.IsDeleted && x.IndustryId == industry.Id)
                .OrderByDescending(x => x.SubmittedAt).Select(x => (DateTime?)x.SubmittedAt).FirstOrDefaultAsync();
            var risk = await _db.ComplianceReviews.AsNoTracking().Where(x => !x.IsDeleted && x.ComplianceSubmission.IndustryId == industry.Id)
                .OrderByDescending(x => x.ReviewDate).Select(x => x.RiskLevel).FirstOrDefaultAsync() ?? "Low";
            var score = reviewed == 0 ? 0 : Math.Round(approved * 100m / reviewed, 2);
            rows.Add(new IndustryComplianceDto
            {
                IndustryId = industry.Id,
                IndustryName = industry.CompanyName,
                RegistrationId = industry.RegistrationId,
                SectorName = industry.SectorName,
                State = "Unspecified",
                ComplianceScore = score,
                OpenIssues = openIssues,
                LastFilingDate = latest ?? DateTime.MinValue,
                ComplianceStatus = score >= 80 && openIssues == 0 ? "Compliant" : score >= 50 ? "NeedsAttention" : "NonCompliant",
                RiskLevel = risk,
                NextAuditDate = DateTime.MinValue,
                CorrectiveAction = openIssues == 0 ? "None" : $"{openIssues} open action(s)"
            });
        }

        var issues = await _db.CorrectiveActions.AsNoTracking().Where(x => !x.IsDeleted)
            .OrderByDescending(x => x.CreatedAt).Take(20)
            .Select(x => new ViolationDto
            {
                Id = x.Id,
                IndustryName = x.ComplianceReview.ComplianceSubmission.Industry.CompanyName,
                ViolationTitle = x.Title,
                Description = x.Description,
                RiskLevel = x.ComplianceReview.RiskLevel,
                Status = x.Status,
                ReportedOn = x.CreatedAt
            }).ToListAsync();

        var severity = await _db.CorrectiveActions.AsNoTracking().Where(x => !x.IsDeleted)
            .GroupBy(x => x.Severity).Select(g => new { Name = g.Key, Count = g.Count() }).ToListAsync();
        var totalIssues = severity.Sum(x => x.Count);

        return new ComplianceAnalyticsResponseDto
        {
            Metrics = new ComplianceMetricsDto
            {
                OverallCompliancePercentage = rows.Count == 0 ? 0 : Math.Round(rows.Average(x => x.ComplianceScore), 2),
                CompliantIndustries = rows.Count(x => x.ComplianceStatus == "Compliant"),
                OpenViolations = issues.Count(x => x.Status != "Closed"),
                PendingAudits = 0
            },
            IndustryComplianceRecords = rows,
            SectorCompliance = rows.GroupBy(x => x.SectorName).Select(g => new SectorComplianceDto
            {
                SectorName = g.Key,
                CompliancePercentage = Math.Round(g.Average(x => x.ComplianceScore), 2)
            }).ToList(),
            StateCompliance = new(),
            ViolationCategories = severity.Select(x => new ViolationCategoryDto
            {
                CategoryName = x.Name,
                Percentage = totalIssues == 0 ? 0 : Math.Round(x.Count * 100m / totalIssues, 2)
            }).ToList(),
            RecentViolations = issues,
            UpcomingAudits = new()
        };
    }

    public async Task SaveReviewAsync(ComplianceReviewRequestDto request)
    {
        var reviewerId = _guard.RequireGovernmentUser();
        ArgumentNullException.ThrowIfNull(request);
        if (request.ComplianceSubmissionId == Guid.Empty) throw new ArgumentException("Compliance submission Id is required.");
        var reviewStatus = MatchAllowed(request.ReviewStatus, ReviewStatuses, "review status");
        var risk = MatchAllowed(request.RiskLevel, RiskLevels, "risk level");
        if (string.IsNullOrWhiteSpace(request.AuthorityRemarks)) throw new ArgumentException("Authority remarks are required.");

        var submission = await _db.ComplianceSubmissions.FirstOrDefaultAsync(x => !x.IsDeleted && x.Id == request.ComplianceSubmissionId)
            ?? throw new KeyNotFoundException("Compliance submission was not found.");
        var now = _clock.UtcNow;
        await using var tx = await _db.Database.BeginTransactionAsync();
        var review = new ComplianceReview
        {
            Id = Guid.NewGuid(), ComplianceSubmissionId = submission.Id, ReviewerUserId = reviewerId,
            ReviewDate = now, ReviewStatus = reviewStatus, RiskLevel = risk,
            Comments = request.AuthorityRemarks.Trim(), CreatedAt = now, IsDeleted = false
        };
        submission.Status = reviewStatus switch
        {
            "Approved" => "Approved",
            "Rejected" => "Rejected",
            _ => "ReturnedForCorrection"
        };
        submission.UpdatedAt = now;
        await _db.ComplianceReviews.AddAsync(review);
        await _db.AuditLogs.AddAsync(new AuditLog
        {
            Id = Guid.NewGuid(), UserId = reviewerId, UserEmail = _currentUser.Email,
            Module = "GovernmentCompliance", EntityName = "ComplianceSubmission", EntityId = submission.Id,
            Action = "Review", Severity = "Information", Description = $"Submission reviewed as {reviewStatus} with {risk} risk.",
            EventTimestamp = now, IsSuccess = true, IsDeleted = false
        });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task SendNoticeAsync(SendComplianceNoticeRequestDto request)
    {
        var issuerId = _guard.RequireGovernmentUser();
        ArgumentNullException.ThrowIfNull(request);
        if (request.IndustryId == Guid.Empty) throw new ArgumentException("Industry Id is required.");
        if (string.IsNullOrWhiteSpace(request.NoticeMessage)) throw new ArgumentException("Notice message is required.");
        var industry = await _db.Industries.AsNoTracking().FirstOrDefaultAsync(x => !x.IsDeleted && x.Id == request.IndustryId)
            ?? throw new KeyNotFoundException("Industry was not found.");
        var now = _clock.UtcNow;
        await using var tx = await _db.Database.BeginTransactionAsync();
        var notice = new ComplianceNotice
        {
            Id = Guid.NewGuid(), IndustryId = industry.Id, IssuedByUserId = issuerId,
            NoticeMessage = request.NoticeMessage.Trim(), Status = "Issued", IssuedOn = now
        };
        await _db.ComplianceNotices.AddAsync(notice);
        var recipients = await _db.Users.AsNoTracking().Where(x => !x.IsDeleted && x.IsActive && x.IndustryId == industry.Id).Select(x => x.Id).ToListAsync();
        foreach (var userId in recipients)
        {
            await _db.Notifications.AddAsync(new Notification
            {
                Id = Guid.NewGuid(), UserId = userId, NotificationNumber = $"NOT-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..22],
                Category = "Compliance", Title = "Government Compliance Notice", Message = notice.NoticeMessage,
                Severity = NotificationSeverity.Warning, Priority = "High", ReferenceId = notice.Id,
                ReferenceType = "ComplianceNotice", ActionUrl = "/industry/compliance", Channel = "InApp",
                CreatedAt = now, IsDeleted = false
            });
        }
        await _db.AuditLogs.AddAsync(new AuditLog
        {
            Id = Guid.NewGuid(), UserId = issuerId, UserEmail = _currentUser.Email,
            Module = "GovernmentCompliance", EntityName = "ComplianceNotice", EntityId = notice.Id,
            Action = "Create", Description = $"Compliance notice issued to {industry.CompanyName}.",
            Severity = "Warning", EventTimestamp = now, IsSuccess = true, IsDeleted = false
        });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private static string MatchAllowed(string value, IEnumerable<string> allowed, string label)
    {
        var match = allowed.FirstOrDefault(x => string.Equals(x, value?.Trim(), StringComparison.OrdinalIgnoreCase));
        return match ?? throw new ArgumentException($"Unsupported {label}.");
    }
}
