namespace backend.DTOs.Notifications;

/// <summary>Represents a bulk preference upsert for the current user.</summary>
public class UpdateNotificationPreferencesDto
{
    public List<UpdateNotificationPreferenceDto> Preferences { get; set; } = new();
}
