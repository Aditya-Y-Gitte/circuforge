namespace backend.DTOs.Notifications;

public class MarkNotificationReadResultDto
{
    public Guid NotificationId { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
}

public class MarkAllNotificationsReadResultDto
{
    public int UpdatedCount { get; set; }
    public DateTime ReadAt { get; set; }
}

public class UnreadNotificationCountDto
{
    public int UnreadCount { get; set; }
}
