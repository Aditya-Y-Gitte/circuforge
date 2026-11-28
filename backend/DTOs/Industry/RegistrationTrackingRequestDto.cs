namespace backend.DTOs.Industry;

/// <summary>
/// Contains the credentials required to track a registration application.
/// This DTO is accepted only in an HTTP request body.
/// </summary>
public sealed class RegistrationTrackingRequestDto
{
    public string ApplicationReference { get; set; } = string.Empty;

    public string TrackingSecret { get; set; } = string.Empty;
}
