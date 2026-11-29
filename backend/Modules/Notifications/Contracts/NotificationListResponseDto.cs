using backend.DTOs.Common;

namespace backend.DTOs.Notifications;

/// <summary>Represents a paginated notification-center response.</summary>
public class NotificationListResponseDto : PaginationResponseDto<NotificationDto>
{
    public int UnreadCount { get; set; }
}
