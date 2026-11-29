using System.Security.Claims;
using System.Text;
using backend.Models.Identity;
using backend.Modules.Identity;
using backend.Security;
using backend.Services.Auth;
using backend.Services.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace backend.Configuration;

/// <summary>
/// Registers JWT bearer authentication and authentication-domain services.
/// </summary>
public static class AuthenticationConfiguration
{
    public static IServiceCollection AddAuthenticationServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services
            .AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(x => !string.IsNullOrWhiteSpace(x.Issuer), "JWT issuer is required.")
            .Validate(x => !string.IsNullOrWhiteSpace(x.Audience), "JWT audience is required.")
            .Validate(
                x => !string.IsNullOrWhiteSpace(x.SigningKey) &&
                     Encoding.UTF8.GetByteCount(x.SigningKey) >= 32,
                "JWT signing key must contain at least 32 bytes.")
            .Validate(x => x.AccessTokenMinutes > 0, "Access-token lifetime must be positive.")
            .Validate(x => x.RefreshTokenDays > 0, "Refresh-token lifetime must be positive.")
            .Validate(
                x => x.RememberMeRefreshTokenDays >= x.RefreshTokenDays,
                "Remember-me lifetime cannot be shorter than the standard lifetime.")
            .Validate(
                x => x.ClockSkewSeconds is >= 0 and <= 300,
                "JWT clock skew must be between 0 and 300 seconds.")
            .ValidateOnStart();

        var options = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException("JWT configuration is missing.");

        var signingKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(options.SigningKey));

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                jwt.RequireHttpsMetadata = !environment.IsDevelopment();
                jwt.SaveToken = false;
                jwt.MapInboundClaims = false;
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = options.Issuer,
                    ValidateAudience = true,
                    ValidAudience = options.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ClockSkew = TimeSpan.FromSeconds(options.ClockSkewSeconds),
                    NameClaimType = "name",
                    RoleClaimType = ClaimTypes.Role
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            options.AddPolicy(
                AuthorizationPolicies.GovernmentAccess,
                policy => policy.RequireRole(
                    AuthRoles.GovernmentSuperAdmin,
                    AuthRoles.GovernmentOfficer,
                    AuthRoles.SuperAdmin,
                    AuthRoles.GovernmentUser));

            options.AddPolicy(
                AuthorizationPolicies.GovernmentSuperAdmin,
                policy => policy.RequireRole(
                    AuthRoles.GovernmentSuperAdmin,
                    AuthRoles.SuperAdmin));

            options.AddPolicy(
                AuthorizationPolicies.GovernmentOfficer,
                policy => policy.RequireRole(
                    AuthRoles.GovernmentSuperAdmin,
                    AuthRoles.GovernmentOfficer,
                    AuthRoles.SuperAdmin,
                    AuthRoles.GovernmentUser));

            options.AddPolicy(
                AuthorizationPolicies.OrganizationAdmin,
                policy => policy.RequireRole(
                    AuthRoles.OrganizationAdmin,
                    AuthRoles.IndustryAdmin));

            options.AddPolicy(
                AuthorizationPolicies.PasswordResetAdministration,
                policy => policy.RequireRole(
                    AuthRoles.OrganizationAdmin,
                    AuthRoles.IndustryAdmin,
                    AuthRoles.GovernmentSuperAdmin,
                    AuthRoles.SuperAdmin));

            options.AddPolicy(
                AuthorizationPolicies.OrganizationOperationalAccess,
                policy => policy.RequireRole(
                    AuthRoles.OrganizationAdmin,
                    AuthRoles.OrganizationMember,
                    AuthRoles.IndustryAdmin,
                    AuthRoles.PlantUser));
        });
        services.AddHttpContextAccessor();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IPasswordPolicyService, PasswordPolicyService>();
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();

        return services;
    }
}
