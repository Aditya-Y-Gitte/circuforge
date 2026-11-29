namespace backend.Modules.Registration.Contracts;

/// <summary>
/// Establishes the first administrator password for an approved registration
/// application. The tracking secret is accepted only in the request body.
/// </summary>
public sealed class ActivateRegistrationApplicationDto
{
    public string ApplicationReference { get; set; } = string.Empty;
    public string TrackingSecret { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}
