using backend.DTOs.Government.Notifications;

namespace backend.Services.Government;

/// <summary>
/// Provides Government notification-center operations.
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Retrieves the current Government user's
    /// notification-center information.
    /// </summary>
    Task<NotificationCenterResponseDto> GetNotificationsAsync();

    /// <summary>
    /// Marks one notification as read.
    /// </summary>
    Task MarkAsReadAsync(
        Guid notificationId);

    /// <summary>
    /// Marks all current-user notifications as read.
    /// </summary>
    Task MarkAllAsReadAsync();

    /// <summary>
    /// Soft-deletes one current-user notification.
    /// </summary>
    Task DeleteNotificationAsync(
        Guid notificationId);

    /// <summary>
    /// Updates the current Government user's
    /// notification preferences.
    /// </summary>
    Task UpdatePreferencesAsync(
        NotificationPreferenceDto preference);
}
