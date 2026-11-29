namespace backend.DTOs.Notifications;

/// <summary>Represents one notification category preference.</summary>
public class NotificationPreferenceDto
{
    public Guid Id { get; set; }
    public string NotificationType { get; set; } = string.Empty;
    public bool InAppEnabled { get; set; }
    public bool EmailEnabled { get; set; }
    public bool SmsEnabled { get; set; }
    public bool PushEnabled { get; set; }
    public bool TeamsEnabled { get; set; }
    public string MinimumPriority { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
}
