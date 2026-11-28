using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace backend.ConsoleApp.Authentication;

/// <summary>
/// Creates an in-process claims principal so existing services can continue
/// using CurrentUserService without an HTTP controller request.
/// </summary>
public sealed class ConsoleClaimsSession
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ConsoleClaimsSession(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor
            ?? throw new ArgumentNullException(nameof(httpContextAccessor));
    }

    public void Apply(ConsoleSession session)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, session.UserId.ToString()),
            new(JwtRegisteredClaimNames.Sub, session.UserId.ToString()),
            new(ClaimTypes.Name, session.FullName),
            new(ClaimTypes.Email, session.Email),
            new(ClaimTypes.Role, session.Role),
            new("role", session.Role)
        };

        if (session.IndustryId.HasValue)
        {
            claims.Add(new Claim("industryId", session.IndustryId.Value.ToString()));
        }

        var identity = new ClaimsIdentity(claims, "CircuforgeConsole");
        _httpContextAccessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(identity)
        };
    }

    public void Clear()
    {
        _httpContextAccessor.HttpContext = null;
    }
}
