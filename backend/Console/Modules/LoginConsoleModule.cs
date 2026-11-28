using backend.ConsoleApp.Authentication;
using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Auth;
using backend.Services.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp.Modules;

public sealed class LoginConsoleModule
{
    private readonly IServiceProvider _services;
    private readonly ConsoleSession _session;
    private readonly ConsoleClaimsSession _claimsSession;

    public LoginConsoleModule(
        IServiceProvider services,
        ConsoleSession session,
        ConsoleClaimsSession claimsSession)
    {
        _services = services;
        _session = session;
        _claimsSession = claimsSession;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("CIRCUFORGE LOGIN");
        var request = new LoginRequestDto
        {
            Email = ConsolePrompt.Required("Email"),
            Password = ConsolePrompt.Password("Password"),
            Role = ConsolePrompt.Required(
                "Role (INDUSTRY_ADMIN / SUPER_ADMIN / GOVERNMENT_USER / PLANT_USER)"),
            RememberMe = ConsolePrompt.Confirm("Remember this session", false)
        };

        using var scope = _services.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var response = await authService.LoginAsync(request, cancellationToken);
        if (!response.Success)
            throw new UnauthorizedAccessException("Authentication was not successful.");

        _session.Start(
            response.AccessToken,
            response.RefreshToken,
            response.ExpiresIn,
            response.UserId,
            response.OrganizationId,
            response.FullName,
            response.Email,
            response.Role);
        _claimsSession.Apply(_session);
        Environment.SetEnvironmentVariable("CIRCUFORGE_ACCESS_TOKEN", response.AccessToken);
        ConsoleRenderer.Success($"Signed in as {response.FullName} ({response.Role}).");
        ConsoleRenderer.Pause();
    }
}
