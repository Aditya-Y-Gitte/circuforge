using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using backend.Configuration;
using backend.Models.Identity;
using backend.Modules.Identity;
using backend.Services.Infrastructure;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace backend.Services.Auth;

/// <summary>
/// Generates signed JWT access tokens, cryptographically secure refresh tokens,
/// and deterministic hashes for high-entropy tokens.
/// </summary>
public sealed class JwtService : IJwtService
{
    private readonly JwtOptions _options;
    private readonly IDateTimeProvider _dateTimeProvider;

    public JwtService(
        IOptions<JwtOptions> options,
        IDateTimeProvider dateTimeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
        _dateTimeProvider = dateTimeProvider
            ?? throw new ArgumentNullException(nameof(dateTimeProvider));

        ValidateOptions(_options);
    }

    /// <inheritdoc />
    public string GenerateAccessToken(User user, string role, DateTime expiresAt)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (user.Id == Guid.Empty)
        {
            throw new ArgumentException("User identifier cannot be empty.", nameof(user));
        }

        if (string.IsNullOrWhiteSpace(user.Email))
        {
            throw new ArgumentException("User email is required.", nameof(user));
        }

        if (string.IsNullOrWhiteSpace(role))
        {
            throw new ArgumentException("A verified session role is required.", nameof(role));
        }

        var utcNow = _dateTimeProvider.UtcNow;
        var utcExpiration = expiresAt.Kind == DateTimeKind.Utc
            ? expiresAt
            : expiresAt.ToUniversalTime();

        if (utcExpiration <= utcNow)
        {
            throw new ArgumentOutOfRangeException(
                nameof(expiresAt),
                "Access-token expiration must be in the future.");
        }

        var normalizedRole = role.Trim().ToUpperInvariant();
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Email, user.Email),
            new(JwtRegisteredClaimNames.Name, user.FullName),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, normalizedRole),
            new(ClaimNames.SelectedRole, normalizedRole),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (user.IndustryId.HasValue)
        {
            claims.Add(new Claim(
                ClaimNames.OrganizationId,
                user.IndustryId.Value.ToString()));
        }

        var signingKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_options.SigningKey));

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: utcNow,
            expires: utcExpiration,
            signingCredentials: new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <inheritdoc />
    public string GenerateRefreshToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    /// <inheritdoc />
    public string HashToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException("Token is required.", nameof(token));
        }

        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    private static void ValidateOptions(JwtOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Issuer) ||
            string.IsNullOrWhiteSpace(options.Audience) ||
            string.IsNullOrWhiteSpace(options.SigningKey))
        {
            throw new InvalidOperationException("JWT configuration is incomplete.");
        }

        if (Encoding.UTF8.GetByteCount(options.SigningKey) < 32)
        {
            throw new InvalidOperationException(
                "JWT signing key must contain at least 32 bytes.");
        }
    }
}
