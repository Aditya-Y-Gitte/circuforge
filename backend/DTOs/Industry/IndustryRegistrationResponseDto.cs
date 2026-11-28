namespace backend.DTOs.Industry;

/// <summary>
/// Represents the response returned after successfully
/// submitting a temporary industry registration.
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
    /// Gets or sets a human-readable result message.
    /// </summary>
    public string Message { get; set; }
        = string.Empty;
}