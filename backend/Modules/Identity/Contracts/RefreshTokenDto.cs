namespace backend.DTOs.Auth;

/// <summary>
/// Represents a request that operates on an issued refresh token.
/// </summary>
/// <remarks>
/// This DTO is used when refreshing an authenticated session and
/// when revoking a specific session during logout.
/// </remarks>
public class RefreshTokenDto
{
    /// <summary>
    /// Gets or sets the raw refresh token issued to the client.
    /// </summary>
    /// <remarks>
    /// The token must never be written to application logs.
    /// The service will hash the supplied value before performing
    /// a database lookup.
    /// </remarks>
    public string RefreshToken { get; set; }
        = string.Empty;
}
