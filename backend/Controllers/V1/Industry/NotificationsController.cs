using backend.DTOs.Notifications;
using backend.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using IndustryNotificationService =
    backend.Services.Notifications.INotificationService;

namespace backend.Controllers;

/// <summary>Exposes notification-center operations for the authenticated user.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly IndustryNotificationService _service;

    public NotificationsController(IndustryNotificationService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
    }

    [HttpGet]
    public async Task<ActionResult<NotificationListResponseDto>> List(
        [FromQuery] NotificationSearchDto request) =>
        Ok(await _service.GetCurrentUserNotificationsAsync(request));

    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadNotificationCountDto>> UnreadCount() =>
        Ok(await _service.GetUnreadCountAsync());

    [HttpPatch("{notificationId:guid}/read")]
    public async Task<ActionResult<MarkNotificationReadResultDto>> MarkRead(
        Guid notificationId) => Ok(await _service.MarkReadAsync(notificationId));

    [HttpPatch("read-all")]
    public async Task<ActionResult<MarkAllNotificationsReadResultDto>> MarkAllRead() =>
        Ok(await _service.MarkAllReadAsync());

    [HttpGet("preferences")]
    public async Task<ActionResult<List<NotificationPreferenceDto>>> Preferences() =>
        Ok(await _service.GetPreferencesAsync());

    [HttpPut("preferences")]
    public async Task<ActionResult<List<NotificationPreferenceDto>>> UpdatePreferences(
        UpdateNotificationPreferencesDto request) =>
        Ok(await _service.UpdatePreferencesAsync(request));
}
