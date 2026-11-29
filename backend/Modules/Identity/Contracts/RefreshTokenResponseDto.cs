namespace backend.DTOs.Auth;

/// <summary>
/// Represents a renewed authenticated session returned after
/// successful refresh-token validation and rotation.
/// </summary>
public class RefreshTokenResponseDto
{
    /// <summary>
    /// Gets or sets the newly issued JWT access token.
    /// </summary>
    public string AccessToken { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the newly issued replacement refresh token.
    /// </summary>
    /// <remarks>
    /// The refresh workflow must revoke the previous token before
    /// returning this replacement token.
    /// </remarks>
    public string RefreshToken { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the number of seconds remaining before the
    /// new access token expires.
    /// </summary>
    public int ExpiresIn { get; set; }
}
