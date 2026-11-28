using backend.DTOs.Notifications;

namespace backend.Services.Notifications;

/// <summary>Defines notification-center operations for the authenticated user.</summary>
public interface INotificationService
{
    Task<NotificationListResponseDto> GetCurrentUserNotificationsAsync(
        NotificationSearchDto request);
    Task<UnreadNotificationCountDto> GetUnreadCountAsync();
    Task<MarkNotificationReadResultDto> MarkReadAsync(Guid notificationId);
    Task<MarkAllNotificationsReadResultDto> MarkAllReadAsync();
    Task<List<NotificationPreferenceDto>> GetPreferencesAsync();
    Task<List<NotificationPreferenceDto>> UpdatePreferencesAsync(
        UpdateNotificationPreferencesDto request);
}
