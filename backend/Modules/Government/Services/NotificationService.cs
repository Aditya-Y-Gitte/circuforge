using backend.Data;
using backend.DTOs.Government.Notifications;
using backend.Enums;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Government;

public sealed class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _db;
    private readonly IGovernmentAccessGuard _guard;
    private readonly IDateTimeProvider _clock;

    public NotificationService(ApplicationDbContext db, IGovernmentAccessGuard guard, IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _guard = guard ?? throw new ArgumentNullException(nameof(guard));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<NotificationCenterResponseDto> GetNotificationsAsync()
    {
        var userId = _guard.RequireGovernmentUser();
        var now = _clock.UtcNow;
        var query = _db.Notifications.AsNoTracking().Where(x => !x.IsDeleted && x.UserId == userId && !x.IsArchived && (!x.ExpiresAt.HasValue || x.ExpiresAt > now));
        var items = await query.OrderByDescending(x => x.CreatedAt).Select(x => new GovernmentNotificationDto
        {
            Id = x.Id, Category = x.Category, Title = x.Title, Message = x.Message,
            OrganizationName = "", ReferenceNumber = x.NotificationNumber, Priority = x.Priority,
            IsRead = x.IsRead, CreatedAt = x.CreatedAt, RedirectUrl = x.ActionUrl ?? ""
        }).ToListAsync();
        var preferences = await _db.NotificationPreferences.AsNoTracking().Where(x => !x.IsDeleted && x.UserId == userId).ToListAsync();
        return new NotificationCenterResponseDto
        {
            Metrics = new NotificationMetricsDto
            {
                TotalNotifications = items.Count,
                UnreadNotifications = items.Count(x => !x.IsRead),
                ComplianceAlerts = items.Count(x => x.Category == "Compliance"),
                TransactionNotifications = items.Count(x => x.Category == "Transaction")
            },
            Notifications = items,
            Preferences = new NotificationPreferenceDto
            {
                InAppNotifications = preferences.Count == 0 || preferences.Any(x => x.IsEnabled && x.InAppEnabled),
                EmailNotifications = preferences.Any(x => x.IsEnabled && x.EmailEnabled),
                SmsNotifications = preferences.Any(x => x.IsEnabled && x.SmsEnabled),
                CriticalAlerts = preferences.Count == 0 || preferences.Any(x => x.IsEnabled && (x.MinimumPriority == "High" || x.MinimumPriority == "Urgent"))
            },
            CategorySummary = items.GroupBy(x => x.Category).Select(g => new NotificationCategorySummaryDto
            {
                CategoryName = g.Key, NotificationCount = g.Count(),
                Percentage = items.Count == 0 ? 0 : Math.Round(g.Count() * 100m / items.Count, 2)
            }).ToList(),
            AttentionRequired = items.Where(x => !x.IsRead && (x.Priority == "High" || x.Priority == "Urgent"))
                .Select(x => new AttentionRequiredDto { Id = x.Id, Title = x.Title, Description = x.Message, Count = 1, RedirectUrl = x.RedirectUrl }).ToList()
        };
    }

    public async Task MarkAsReadAsync(Guid notificationId)
    {
        var userId = _guard.RequireGovernmentUser();
        var item = await _db.Notifications.FirstOrDefaultAsync(x => !x.IsDeleted && x.UserId == userId && x.Id == notificationId)
            ?? throw new KeyNotFoundException("Notification was not found.");
        item.IsRead = true; item.ReadAt = _clock.UtcNow; item.UpdatedAt = _clock.UtcNow; item.UpdatedByUserId = userId;
        await _db.SaveChangesAsync();
    }

    public async Task MarkAllAsReadAsync()
    {
        var userId = _guard.RequireGovernmentUser();
        var now = _clock.UtcNow;
        var items = await _db.Notifications.Where(x => !x.IsDeleted && x.UserId == userId && !x.IsRead).ToListAsync();
        foreach (var item in items) { item.IsRead = true; item.ReadAt = now; item.UpdatedAt = now; item.UpdatedByUserId = userId; }
        await _db.SaveChangesAsync();
    }

    public async Task DeleteNotificationAsync(Guid notificationId)
    {
        var userId = _guard.RequireGovernmentUser();
        var item = await _db.Notifications.FirstOrDefaultAsync(x => !x.IsDeleted && x.UserId == userId && x.Id == notificationId)
            ?? throw new KeyNotFoundException("Notification was not found.");
        item.IsDeleted = true; item.UpdatedAt = _clock.UtcNow; item.UpdatedByUserId = userId;
        await _db.SaveChangesAsync();
    }

    public async Task UpdatePreferencesAsync(NotificationPreferenceDto preference)
    {
        ArgumentNullException.ThrowIfNull(preference);
        var userId = _guard.RequireGovernmentUser();
        var now = _clock.UtcNow;
        var categories = new[] { "Marketplace", "Exchange", "Transaction", "Shipment", "Compliance", "Certificate", "System" };
        var existing = await _db.NotificationPreferences.Where(x => !x.IsDeleted && x.UserId == userId).ToListAsync();
        foreach (var category in categories)
        {
            var item = existing.FirstOrDefault(x => x.NotificationType == category);
            if (item is null)
            {
                item = new Models.Notifications.NotificationPreference { Id = Guid.NewGuid(), UserId = userId, NotificationType = category, CreatedAt = now, IsDeleted = false };
                await _db.NotificationPreferences.AddAsync(item);
            }
            item.InAppEnabled = preference.InAppNotifications;
            item.EmailEnabled = preference.EmailNotifications;
            item.SmsEnabled = preference.SmsNotifications;
            item.MinimumPriority = preference.CriticalAlerts ? "High" : "Normal";
            item.IsEnabled = true; item.UpdatedAt = now; item.UpdatedByUserId = userId;
        }
        await _db.SaveChangesAsync();
    }
}
