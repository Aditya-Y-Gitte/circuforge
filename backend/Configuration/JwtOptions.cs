namespace backend.Configuration;

/// <summary>
/// Defines configuration values used to generate and validate
/// JSON Web Tokens for Circuforge authentication.
/// </summary>
public sealed class JwtOptions
{
    /// <summary>
    /// Configuration section name used in application settings.
    /// </summary>
    public const string SectionName = "Jwt";

    /// <summary>
    /// Gets or sets the trusted token issuer.
    /// </summary>
    public string Issuer { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the intended token audience.
    /// </summary>
    public string Audience { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the symmetric signing key.
    /// </summary>
    /// <remarks>
    /// The key must not be committed to source control. Store it
    /// through .NET User Secrets in development and a managed secret
    /// provider in deployed environments.
    /// </remarks>
    public string SigningKey { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets the access-token lifetime in minutes.
    /// </summary>
    public int AccessTokenMinutes { get; set; }
        = 15;

    /// <summary>
    /// Gets or sets the normal refresh-token lifetime in days.
    /// </summary>
    public int RefreshTokenDays { get; set; }
        = 7;

    /// <summary>
    /// Gets or sets the extended refresh-token lifetime in days
    /// when the user selects remember me.
    /// </summary>
    public int RememberMeRefreshTokenDays { get; set; }
        = 30;

    /// <summary>
    /// Gets or sets the clock-skew allowance in seconds used during
    /// JWT lifetime validation.
    /// </summary>
    public int ClockSkewSeconds { get; set; }
        = 60;
}