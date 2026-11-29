namespace backend.Modules.Registration.Contracts;

/// <summary>
/// A government-review queue item for a registration application.
/// </summary>
public sealed class RegistrationApplicationQueueItemDto
{
    public Guid Id { get; set; }
    public string ApplicationReference { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string SectorName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public DateTime? ReviewStartedAt { get; set; }
}
