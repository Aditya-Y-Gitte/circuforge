
namespace backend.Models.Government;

public class GovernmentNotification
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Category { get; set; }
        = string.Empty;

    public string Title { get; set; }
        = string.Empty;

    public string Message { get; set; }
        = string.Empty;

    public string OrganizationName { get; set; }
        = string.Empty;

    public string ReferenceNumber { get; set; }
        = string.Empty;

    public string Priority { get; set; }
        = string.Empty;

    public bool IsRead { get; set; }

    public string RedirectUrl { get; set; }
        = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? ReadAt { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }
}

