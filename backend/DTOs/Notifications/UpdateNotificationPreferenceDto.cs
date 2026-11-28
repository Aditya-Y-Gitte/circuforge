namespace backend.DTOs.Notifications;

/// <summary>Represents an upsert for one notification category preference.</summary>
public class UpdateNotificationPreferenceDto
{
    public string NotificationType { get; set; } = string.Empty;
    public bool InAppEnabled { get; set; } = true;
    public bool EmailEnabled { get; set; } = true;
    public bool SmsEnabled { get; set; }
    public bool PushEnabled { get; set; }
    public bool TeamsEnabled { get; set; }
    public string MinimumPriority { get; set; } = "Normal";
    public bool IsEnabled { get; set; } = true;
}
