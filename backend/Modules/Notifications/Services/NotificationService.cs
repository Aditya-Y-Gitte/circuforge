using backend.Data;
using backend.DTOs.Notifications;
using backend.Models.Notifications;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Notifications;

/// <summary>
/// Provides notification-center operations scoped to the authenticated user.
/// </summary>
public sealed class NotificationService : INotificationService
{
    private static readonly HashSet<string> AllowedTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Marketplace",
            "Exchange",
            "Transaction",
            "Shipment",
            "Compliance",
            "Certificate",
            "Registration",
            "UserManagement",
            "System"
        };

    private static readonly HashSet<string> AllowedPriorities =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Low",
            "Normal",
            "High",
            "Urgent"
        };

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;

    /// <summary>
    /// Initializes the current-user notification service.
    /// </summary>
    public NotificationService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider)
    {
        _context = context
            ?? throw new ArgumentNullException(nameof(context));

        _currentUserService = currentUserService
            ?? throw new ArgumentNullException(
                nameof(currentUserService));

        _dateTimeProvider = dateTimeProvider
            ?? throw new ArgumentNullException(
                nameof(dateTimeProvider));
    }

    /// <inheritdoc />
    public async Task<NotificationListResponseDto>
        GetCurrentUserNotificationsAsync(
            NotificationSearchDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatePaging(
            request.PageNumber,
            request.PageSize);

        ValidateDateRange(
            request.FromDate,
            request.ToDate);

        ValidateOptionalPriority(request.Priority);
        ValidateOptionalType(request.Category);

        var userId = GetCurrentUserId();
        var utcNow = _dateTimeProvider.UtcNow;

        var query = BuildActiveNotificationQuery(
            userId,
            utcNow,
            tracking: false);

        query = ApplyFilters(query, request);

        var totalRecords = await query.CountAsync();

        var unreadCount = await BuildActiveNotificationQuery(
                userId,
                utcNow,
                tracking: false)
            .CountAsync(notification =>
                !notification.IsRead &&
                !notification.IsArchived);

        var items = await query
            .OrderBy(notification => notification.IsRead)
            .ThenByDescending(notification =>
                notification.Priority == "Urgent"
                    ? 4
                    : notification.Priority == "High"
                        ? 3
                        : notification.Priority == "Normal"
                            ? 2
                            : 1)
            .ThenByDescending(notification =>
                notification.CreatedAt)
            .ThenByDescending(notification =>
                notification.Id)
            .Skip(
                (request.PageNumber - 1) *
                request.PageSize)
            .Take(request.PageSize)
            .Select(notification => new NotificationDto
            {
                Id = notification.Id,
                NotificationNumber =
                    notification.NotificationNumber,
                Category = notification.Category,
                Title = notification.Title,
                Message = notification.Message,
                Severity = notification.Severity,
                Priority = notification.Priority,
                IsRead = notification.IsRead,
                ReadAt = notification.ReadAt,
                IsArchived = notification.IsArchived,
                ReferenceId = notification.ReferenceId,
                ReferenceType = notification.ReferenceType,
                ActionUrl = notification.ActionUrl,
                Channel = notification.Channel,
                CreatedAt = notification.CreatedAt,
                ExpiresAt = notification.ExpiresAt
            })
            .ToListAsync();

        return new NotificationListResponseDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords,
            TotalPages = totalRecords == 0
                ? 0
                : (int)Math.Ceiling(
                    totalRecords /
                    (double)request.PageSize),
            UnreadCount = unreadCount
        };
    }

    /// <inheritdoc />
    public async Task<UnreadNotificationCountDto>
        GetUnreadCountAsync()
    {
        var userId = GetCurrentUserId();
        var utcNow = _dateTimeProvider.UtcNow;

        var unreadCount = await BuildActiveNotificationQuery(
                userId,
                utcNow,
                tracking: false)
            .CountAsync(notification =>
                !notification.IsRead &&
                !notification.IsArchived);

        return new UnreadNotificationCountDto
        {
            UnreadCount = unreadCount
        };
    }

    /// <inheritdoc />
    public async Task<MarkNotificationReadResultDto>
        MarkReadAsync(Guid notificationId)
    {
        ValidateIdentifier(
            notificationId,
            "Notification");

        var userId = GetCurrentUserId();

        var notification = await _context.Notifications
            .FirstOrDefaultAsync(existingNotification =>
                existingNotification.Id == notificationId &&
                existingNotification.UserId == userId &&
                !existingNotification.IsDeleted)
            ?? throw new KeyNotFoundException(
                "Notification was not found for the current user.");

        if (!notification.IsRead)
        {
            var utcNow = _dateTimeProvider.UtcNow;

            notification.IsRead = true;
            notification.ReadAt = utcNow;
            notification.UpdatedAt = utcNow;
            notification.UpdatedByUserId = userId;

            await _context.SaveChangesAsync();
        }

        return new MarkNotificationReadResultDto
        {
            NotificationId = notification.Id,
            IsRead = notification.IsRead,
            ReadAt = notification.ReadAt
        };
    }

    /// <inheritdoc />
    public async Task<MarkAllNotificationsReadResultDto>
        MarkAllReadAsync()
    {
        var userId = GetCurrentUserId();
        var utcNow = _dateTimeProvider.UtcNow;

        var notifications = await BuildActiveNotificationQuery(
                userId,
                utcNow,
                tracking: true)
            .Where(notification =>
                !notification.IsRead &&
                !notification.IsArchived)
            .ToListAsync();

        foreach (var notification in notifications)
        {
            notification.IsRead = true;
            notification.ReadAt = utcNow;
            notification.UpdatedAt = utcNow;
            notification.UpdatedByUserId = userId;
        }

        if (notifications.Count > 0)
        {
            await _context.SaveChangesAsync();
        }

        return new MarkAllNotificationsReadResultDto
        {
            UpdatedCount = notifications.Count,
            ReadAt = utcNow
        };
    }

    /// <inheritdoc />
    public async Task<List<NotificationPreferenceDto>>
        GetPreferencesAsync()
    {
        var userId = GetCurrentUserId();

        return await _context.NotificationPreferences
            .AsNoTracking()
            .Where(preference =>
                preference.UserId == userId &&
                !preference.IsDeleted)
            .OrderBy(preference =>
                preference.NotificationType)
            .Select(preference =>
                new NotificationPreferenceDto
                {
                    Id = preference.Id,
                    NotificationType =
                        preference.NotificationType,
                    InAppEnabled =
                        preference.InAppEnabled,
                    EmailEnabled =
                        preference.EmailEnabled,
                    SmsEnabled =
                        preference.SmsEnabled,
                    PushEnabled =
                        preference.PushEnabled,
                    TeamsEnabled =
                        preference.TeamsEnabled,
                    MinimumPriority =
                        preference.MinimumPriority,
                    IsEnabled = preference.IsEnabled
                })
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<List<NotificationPreferenceDto>>
        UpdatePreferencesAsync(
            UpdateNotificationPreferencesDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Preferences is null ||
            request.Preferences.Count == 0)
        {
            throw new ArgumentException(
                "At least one preference is required.",
                nameof(request));
        }

        var duplicateTypes = request.Preferences
            .Where(preference =>
                !string.IsNullOrWhiteSpace(
                    preference.NotificationType))
            .GroupBy(
                preference =>
                    preference.NotificationType.Trim(),
                StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        if (duplicateTypes.Count > 0)
        {
            throw new ArgumentException(
                "Duplicate notification types are not allowed.",
                nameof(request));
        }

        foreach (var preference in request.Preferences)
        {
            ValidatePreference(preference);
        }

        var userId = GetCurrentUserId();
        var utcNow = _dateTimeProvider.UtcNow;

        var normalizedTypes = request.Preferences
            .Select(preference =>
                CanonicalizeAllowedValue(
                    AllowedTypes,
                    preference.NotificationType))
            .ToList();

        var existingPreferences = await _context
            .NotificationPreferences
            .Where(preference =>
                preference.UserId == userId &&
                !preference.IsDeleted)
            .ToListAsync();

        for (var index = 0;
             index < request.Preferences.Count;
             index++)
        {
            var requestPreference =
                request.Preferences[index];

            var notificationType =
                normalizedTypes[index];

            var minimumPriority =
                CanonicalizeAllowedValue(
                    AllowedPriorities,
                    requestPreference.MinimumPriority);

            var preference = existingPreferences
                .FirstOrDefault(existingPreference =>
                    string.Equals(
                        existingPreference.NotificationType,
                        notificationType,
                        StringComparison.OrdinalIgnoreCase));

            if (preference is null)
            {
                preference = new NotificationPreference
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    NotificationType = notificationType,
                    CreatedAt = utcNow,
                    CreatedByUserId = userId,
                    IsDeleted = false
                };

                await _context.NotificationPreferences
                    .AddAsync(preference);

                existingPreferences.Add(preference);
            }
            else
            {
                preference.UpdatedAt = utcNow;
                preference.UpdatedByUserId = userId;
            }

            preference.InAppEnabled =
                requestPreference.InAppEnabled;

            preference.EmailEnabled =
                requestPreference.EmailEnabled;

            preference.SmsEnabled =
                requestPreference.SmsEnabled;

            preference.PushEnabled =
                requestPreference.PushEnabled;

            preference.TeamsEnabled =
                requestPreference.TeamsEnabled;

            preference.MinimumPriority = minimumPriority;
            preference.IsEnabled = requestPreference.IsEnabled;
        }

        await _context.SaveChangesAsync();

        return await GetPreferencesAsync();
    }

    private IQueryable<Notification>
        BuildActiveNotificationQuery(
            Guid userId,
            DateTime utcNow,
            bool tracking)
    {
        IQueryable<Notification> query =
            _context.Notifications;

        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        return query.Where(notification =>
            notification.UserId == userId &&
            !notification.IsDeleted &&
            !notification.IsExpired &&
            (!notification.ExpiresAt.HasValue ||
             notification.ExpiresAt.Value > utcNow));
    }

    private static IQueryable<Notification> ApplyFilters(
        IQueryable<Notification> query,
        NotificationSearchDto request)
    {
        query = request.IsArchived.HasValue
            ? query.Where(notification =>
                notification.IsArchived ==
                request.IsArchived.Value)
            : query.Where(notification =>
                !notification.IsArchived);

        if (request.IsRead.HasValue)
        {
            query = query.Where(notification =>
                notification.IsRead ==
                request.IsRead.Value);
        }

        if (request.Severity.HasValue)
        {
            query = query.Where(notification =>
                notification.Severity ==
                request.Severity.Value);
        }

        if (!string.IsNullOrWhiteSpace(
                request.Category))
        {
            var category = request.Category.Trim();

            query = query.Where(notification =>
                EF.Functions.ILike(
                    notification.Category,
                    category));
        }

        if (!string.IsNullOrWhiteSpace(
                request.Priority))
        {
            var priority = request.Priority.Trim();

            query = query.Where(notification =>
                EF.Functions.ILike(
                    notification.Priority,
                    priority));
        }

        if (request.FromDate.HasValue)
        {
            query = query.Where(notification =>
                notification.CreatedAt >=
                request.FromDate.Value);
        }

        if (request.ToDate.HasValue)
        {
            query = query.Where(notification =>
                notification.CreatedAt <=
                request.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(
                request.SearchTerm))
        {
            var pattern =
                $"%{request.SearchTerm.Trim()}%";

            query = query.Where(notification =>
                EF.Functions.ILike(
                    notification.Title,
                    pattern) ||
                EF.Functions.ILike(
                    notification.Message,
                    pattern) ||
                EF.Functions.ILike(
                    notification.NotificationNumber,
                    pattern));
        }

        return query;
    }

    private Guid GetCurrentUserId()
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedAccessException(
                "The current request is not authenticated.");
        }

        var userId = _currentUserService.UserId;

        if (userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Authenticated user ID is unavailable.");
        }

        return userId;
    }

    private static void ValidatePaging(
        int pageNumber,
        int pageSize)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageNumber),
                "Page number must be at least 1.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                "Page size must be between 1 and 100.");
        }
    }

    private static void ValidateDateRange(
        DateTime? fromDate,
        DateTime? toDate)
    {
        if (fromDate.HasValue &&
            toDate.HasValue &&
            fromDate.Value > toDate.Value)
        {
            throw new ArgumentException(
                "FromDate cannot follow ToDate.");
        }
    }

    private static void ValidateOptionalPriority(
        string? priority)
    {
        if (!string.IsNullOrWhiteSpace(priority) &&
            !AllowedPriorities.Contains(priority.Trim()))
        {
            throw new ArgumentException(
                "Priority must be Low, Normal, High, or Urgent.",
                nameof(priority));
        }
    }

    private static void ValidateOptionalType(
        string? notificationType)
    {
        if (!string.IsNullOrWhiteSpace(notificationType) &&
            !AllowedTypes.Contains(notificationType.Trim()))
        {
            throw new ArgumentException(
                "Unsupported notification category.",
                nameof(notificationType));
        }
    }

    private static void ValidatePreference(
        UpdateNotificationPreferenceDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(
                dto.NotificationType) ||
            !AllowedTypes.Contains(
                dto.NotificationType.Trim()))
        {
            throw new ArgumentException(
                "Unsupported notification type.",
                nameof(dto.NotificationType));
        }

        if (string.IsNullOrWhiteSpace(
                dto.MinimumPriority) ||
            !AllowedPriorities.Contains(
                dto.MinimumPriority.Trim()))
        {
            throw new ArgumentException(
                "Minimum priority must be Low, Normal, " +
                "High, or Urgent.",
                nameof(dto.MinimumPriority));
        }
    }

    private static string CanonicalizeAllowedValue(
        IEnumerable<string> allowedValues,
        string value)
    {
        return allowedValues.First(allowedValue =>
            string.Equals(
                allowedValue,
                value.Trim(),
                StringComparison.OrdinalIgnoreCase));
    }

    private static void ValidateIdentifier(
        Guid id,
        string entityName)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                $"{entityName} identifier is required.",
                nameof(id));
        }
    }
}
