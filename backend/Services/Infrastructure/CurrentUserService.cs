using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using backend.Modules.Identity;
using Microsoft.AspNetCore.Http;

namespace backend.Services.Infrastructure;

/// <summary>
/// Reads the current authenticated user's identity and authorization
/// values from ASP.NET Core claims.
/// </summary>
public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="CurrentUserService"/> class.
    /// </summary>
    /// <param name="httpContextAccessor">
    /// Accessor for the current HTTP request context.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the HTTP context accessor is null.
    /// </exception>
    public CurrentUserService(
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor =
            httpContextAccessor
            ?? throw new ArgumentNullException(
                nameof(httpContextAccessor));
    }

    private ClaimsPrincipal? Principal =>
        _httpContextAccessor.HttpContext?.User;

    /// <inheritdoc />
    public bool IsAuthenticated =>
        Principal?.Identity?.IsAuthenticated == true;

    /// <inheritdoc />
    public Guid UserId
    {
        get
        {
            var value = FindClaimValue(
                JwtRegisteredClaimNames.Sub,
                ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(value, out var userId) ||
                userId == Guid.Empty)
            {
                throw new UnauthorizedAccessException(
                    "The authenticated user identifier is missing or invalid.");
            }

            return userId;
        }
    }

    /// <inheritdoc />
    public string Email
    {
        get
        {
            var value = FindClaimValue(
                JwtRegisteredClaimNames.Email,
                ClaimTypes.Email);

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new UnauthorizedAccessException(
                    "The authenticated user email claim is missing.");
            }

            return value;
        }
    }

    /// <inheritdoc />
    public string Role
    {
        get
        {
            var value = FindClaimValue(
                ClaimNames.SelectedRole,
                ClaimTypes.Role,
                "role");

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new UnauthorizedAccessException(
                    "The authenticated user role claim is missing.");
            }

            return value;
        }
    }

    /// <inheritdoc />
    public Guid? IndustryId
    {
        get
        {
            var value = FindClaimValue(
                ClaimNames.OrganizationId);

            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            if (!Guid.TryParse(
                    value,
                    out var industryId) ||
                industryId == Guid.Empty)
            {
                throw new UnauthorizedAccessException(
                    "The authenticated organization identifier is invalid.");
            }

            return industryId;
        }
    }

    /// <summary>
    /// Finds the first populated value matching one of the supplied
    /// claim names.
    /// </summary>
    private string? FindClaimValue(
        params string[] claimNames)
    {
        if (!IsAuthenticated)
        {
            throw new UnauthorizedAccessException(
                "The current request is not authenticated.");
        }

        foreach (var claimName in claimNames)
        {
            var value = Principal?
                .FindFirst(claimName)?
                .Value;

            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }
}