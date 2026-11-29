
namespace backend.DTOs.Government.Notifications;

public class NotificationCenterResponseDto
{
    public NotificationMetricsDto Metrics { get; set; }
        = new();

    public List<GovernmentNotificationDto> Notifications { get; set; }
        = new();

    public NotificationPreferenceDto Preferences { get; set; }
        = new();

    public List<NotificationCategorySummaryDto> CategorySummary { get; set; }
        = new();

    public List<AttentionRequiredDto> AttentionRequired { get; set; }
        = new();
}

public class NotificationMetricsDto
{
    public int TotalNotifications { get; set; }

    public int UnreadNotifications { get; set; }

    public int ComplianceAlerts { get; set; }

    public int TransactionNotifications { get; set; }
}

public class GovernmentNotificationDto
{
    public Guid Id { get; set; }

    public string Category { get; set; }
        = string.Empty;

    public string Title { get; set; }
        = string.Empty;

    public string Message { get; set; }
        = string.Empty;

    public string OrganizationName { get; set; }
        = string.Empty;

    public string ReferenceNumber { get; set; }
        = string.Empty;

    public string Priority { get; set; }
        = string.Empty;

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }

    public string RedirectUrl { get; set; }
        = string.Empty;
}

public class NotificationPreferenceDto
{
    public bool InAppNotifications { get; set; }

    public bool EmailNotifications { get; set; }

    public bool SmsNotifications { get; set; }

    public bool CriticalAlerts { get; set; }
}

public class NotificationCategorySummaryDto
{
    public string CategoryName { get; set; }
        = string.Empty;

    public int NotificationCount { get; set; }

    public decimal Percentage { get; set; }
}

public class AttentionRequiredDto
{
    public Guid Id { get; set; }

    public string Title { get; set; }
        = string.Empty;

    public string Description { get; set; }
        = string.Empty;

    public int Count { get; set; }

    public string RedirectUrl { get; set; }
        = string.Empty;
}

public class NotificationFilterDto
{
    public string? SearchText { get; set; }

    public string? Category { get; set; }

    public string? Priority { get; set; }

    public string? DateRange { get; set; }

    public bool? UnreadOnly { get; set; }
}

public class MarkNotificationReadDto
{
    public Guid NotificationId { get; set; }
}

public class MarkAllNotificationsReadDto
{
}

public class DeleteNotificationDto
{
    public Guid NotificationId { get; set; }
}

public class BulkNotificationActionDto
{
    public List<Guid> NotificationIds { get; set; }
        = new();

    public string ActionType { get; set; }
        = string.Empty;
}
