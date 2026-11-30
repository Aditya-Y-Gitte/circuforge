using backend.ConsoleApp.Authentication;
using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Auth;
using backend.Modules.Identity;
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
        ConsoleRenderer.Instruction(
            "Choose the role assigned to your account. Your password will be masked as you type.");
        var supportedRoles = new[]
        {
            AuthRoles.GovernmentSuperAdmin,
            AuthRoles.GovernmentOfficer,
            AuthRoles.OrganizationAdmin,
            AuthRoles.OrganizationMember,
            AuthRoles.SuperAdmin,
            AuthRoles.IndustryAdmin,
            AuthRoles.PlantUser,
            AuthRoles.GovernmentUser,
            AuthRoles.ComplianceOfficer,
            AuthRoles.Viewer
        };
        var roleOptions = new[] { "Back" }
            .Concat(supportedRoles)
            .ToArray();
        var selectedRole = ConsolePrompt.Menu(
            "SELECT YOUR ROLE",
            roleOptions);
        if (selectedRole == 0)
        {
            return;
        }

        ConsoleRenderer.Instruction("Enter the email address and password for this account.");
        var request = new LoginRequestDto
        {
            Email = ConsolePrompt.RequiredEmail("Email"),
            Password = ConsolePrompt.Password("Password"),
            Role = supportedRoles[selectedRole - 1],
            RememberMe = ConsolePrompt.Confirm("Remember this session", false)
        };

        using var scope = _services.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        backend.DTOs.Auth.LoginResponseDto response;
        try
        {
            response = await ConsoleRenderer.WithLoadingAsync(
                "Signing in",
                () => authService.LoginAsync(request, cancellationToken));
        }
        catch (UnauthorizedAccessException exception)
            when (exception.Message == "Invalid email, password, or role.")
        {
            ConsoleRenderer.Error(exception);
            System.Console.WriteLine(
                "If you recently registered an Industry, use Track registration to " +
                "check its status. An approved applicant can sign in with the primary " +
                "contact email and password set during registration; pending applicants " +
                "must wait for a decision, and rejected applicants can read the reason " +
                "in the status history.");
            ConsoleRenderer.Pause();
            return;
        }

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
