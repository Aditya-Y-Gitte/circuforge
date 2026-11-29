using backend.Data;
using backend.DTOs.Compliance;
using backend.Models.Compliance;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Compliance;

public class CorrectiveActionService : ICorrectiveActionService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public CorrectiveActionService(ApplicationDbContext db, ICurrentUserService currentUser, IDateTimeProvider clock)
    {
        _db = db; _currentUser = currentUser; _clock = clock;
    }

    public async Task<CorrectiveActionListResponseDto> GetCurrentIndustryActionsAsync(CorrectiveActionSearchDto request)
    {
        ComplianceValidation.ValidatePaging(request.PageNumber, request.PageSize);
        var industryId = ComplianceValidation.GetIndustryId(_currentUser);
        var today = DateOnly.FromDateTime(_clock.UtcNow);
        var query = _db.CorrectiveActions.AsNoTracking().Where(x =>
            x.ComplianceReview.ComplianceSubmission.IndustryId == industryId && !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(request.Severity)) query = query.Where(x => EF.Functions.ILike(x.Severity, request.Severity.Trim()));
        if (request.OverdueOnly == true) query = query.Where(x => x.DueDate < today && x.Status != "Closed");
        var total = await query.CountAsync();
        var entities = await query.OrderBy(x => x.DueDate).Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize).ToListAsync();
        var items = entities.Select(x => Project(x, today)).ToList();
        if (!string.IsNullOrWhiteSpace(request.Status)) items = items.Where(x => string.Equals(x.Status, request.Status.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        return new CorrectiveActionListResponseDto { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalRecords = total, TotalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)request.PageSize) };
    }

    public async Task<CorrectiveActionDto> UpdateAsync(Guid actionId, UpdateCorrectiveActionDto dto)
    {
        var action = await Owned(actionId);
        var target = dto.Status.Trim();
        var allowed = action.Status switch
        {
            "Open" => new[] { "InProgress" },
            "InProgress" => new[] { "SubmittedForReview" },
            "Overdue" => new[] { "InProgress", "SubmittedForReview" },
            _ => Array.Empty<string>()
        };
        if (!allowed.Contains(target, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Transition from {action.Status} to {target} is not allowed.");
        if (target.Equals("SubmittedForReview", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(dto.ResolutionNotes))
            throw new ArgumentException("Resolution notes are required when submitting for review.");
        action.Status = allowed.First(x => x.Equals(target, StringComparison.OrdinalIgnoreCase));
        action.ResolutionNotes = ComplianceValidation.Optional(dto.ResolutionNotes);
        action.EvidenceFileUrl = ComplianceValidation.Optional(dto.EvidenceFileUrl);
        action.UpdatedAt = _clock.UtcNow;
        action.UpdatedByUserId = _currentUser.UserId;
        await _db.SaveChangesAsync();
        return Project(action, DateOnly.FromDateTime(_clock.UtcNow));
    }

    public Task<CorrectiveActionDto> SubmitResolutionAsync(Guid actionId, SubmitCorrectiveActionResolutionDto dto) =>
        UpdateAsync(actionId, new UpdateCorrectiveActionDto { Status = "SubmittedForReview", ResolutionNotes = dto.ResolutionNotes, EvidenceFileUrl = dto.EvidenceFileUrl });

    private async Task<CorrectiveAction> Owned(Guid id)
    {
        var industryId = ComplianceValidation.GetIndustryId(_currentUser);
        return await _db.CorrectiveActions.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && x.ComplianceReview.ComplianceSubmission.IndustryId == industryId)
            ?? throw new KeyNotFoundException("Corrective action was not found for the current industry.");
    }

    internal static CorrectiveActionDto Project(CorrectiveAction x, DateOnly today) => new()
    {
        Id = x.Id, ComplianceReviewId = x.ComplianceReviewId,
        ActionNumber = x.ActionNumber, Title = x.Title,
        Description = x.Description, DueDate = x.DueDate,
        ResolvedDate = x.ResolvedDate,
        Status = x.Status != "Closed" && x.DueDate < today ? "Overdue" : x.Status,
        Severity = x.Severity, ResolutionNotes = x.ResolutionNotes,
        EvidenceFileUrl = x.EvidenceFileUrl
    };
}
