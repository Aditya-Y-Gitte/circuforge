using backend.Enums;

namespace backend.DTOs.Notifications;

/// <summary>Defines notification-center filters and pagination.</summary>
public class NotificationSearchDto
{
    public string? Category { get; set; }
    public NotificationSeverity? Severity { get; set; }
    public string? Priority { get; set; }
    public bool? IsRead { get; set; }
    public bool? IsArchived { get; set; }
    public string? SearchTerm { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
