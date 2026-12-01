
using backend.DTOs.Government.Notifications;
using backend.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using backend.Services.Government;
using backend.Controllers.Government;

using GovernmentNotificationService =
    backend.Services.Government.INotificationService;

/// <summary>
/// Provides notification management APIs for government users.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/government/notifications")]
public class GovernmentNotificationController : ControllerBase
{
    private readonly GovernmentNotificationService _service;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="GovernmentNotificationController"/>.
    /// </summary>
    /// <param name="service">
    /// Notification service dependency.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when service is null.
    /// </exception>
    public GovernmentNotificationController(
        GovernmentNotificationService service)
    {
        _service = service
            ?? throw new ArgumentNullException(nameof(service));
    }

    /// <summary>
    /// Retrieves notifications, metrics,
    /// summaries, and user preferences.
    /// </summary>
    /// <returns>
    /// Notification center data.
    /// </returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get()
    {
        var result =
            await _service.GetNotificationsAsync();

        return Ok(result);
    }

    /// <summary>
    /// Marks a notification as read.
    /// </summary>
    /// <param name="id">
    /// Notification identifier.
    /// </param>
    /// <returns>
    /// Success response.
    /// </returns>
    [HttpPut("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> MarkRead(
        Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(
                "Notification Id is required.");
        }

        await _service.MarkAsReadAsync(id);

        return Ok(new
        {
            Message = "Notification marked as read."
        });
    }

    /// <summary>
    /// Marks all notifications as read.
    /// </summary>
    /// <returns>
    /// Success response.
    /// </returns>
    [HttpPut("read-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllRead()
    {
        await _service.MarkAllAsReadAsync();

        return Ok(new
        {
            Message = "All notifications marked as read."
        });
    }

    /// <summary>
    /// Deletes a notification.
    /// </summary>
    /// <param name="id">
    /// Notification identifier.
    /// </param>
    /// <returns>
    /// Success response.
    /// </returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Delete(
        Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(
                "Notification Id is required.");
        }

        await _service.DeleteNotificationAsync(id);

        return Ok(new
        {
            Message = "Notification deleted successfully."
        });
    }
}
