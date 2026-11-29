using backend.Models.Identity;

namespace backend.Services.Auth;

/// <summary>
/// Defines JWT generation and secure token-hashing operations.
/// </summary>
public interface IJwtService
{
    /// <summary>
    /// Generates a signed JWT for a verified user and session role.
    /// </summary>
    string GenerateAccessToken(
        User user,
        string role,
        DateTime expiresAt);

    /// <summary>
    /// Generates a cryptographically secure raw refresh token.
    /// </summary>
    string GenerateRefreshToken();

    /// <summary>
    /// Produces a deterministic cryptographic hash of a raw token.
    /// </summary>
    string HashToken(
        string token);
}
