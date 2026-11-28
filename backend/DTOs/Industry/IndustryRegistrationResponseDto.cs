namespace backend.DTOs.Industry;

/// <summary>
/// Represents the response returned after submitting a registration
/// application. The tracking secret is returned only at submission time and
/// is never persisted in plaintext.
/// </summary>
public class IndustryRegistrationResponseDto
{
    /// <summary>
    /// Gets or sets a value indicating whether the registration
    /// operation completed successfully.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the current registration status.
    /// </summary>
    public string Status { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the opaque reference used with the tracking secret.
    /// </summary>
    public string ApplicationReference { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the one-time tracking secret. Applicants must store it
    /// securely because the service stores only its hash.
    /// </summary>
    public string TrackingSecret { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets a human-readable result message.
    /// </summary>
    public string Message { get; set; }
        = string.Empty;
}
