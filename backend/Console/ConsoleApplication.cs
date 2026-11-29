using backend.ConsoleApp.Authentication;
using backend.ConsoleApp.Modules;
using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Auth;
using backend.Modules.Identity;
using backend.Services.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp;

/// <summary>
/// Provides the interactive in-process console used to call
/// existing Circuforge application services.
/// </summary>
public static class ConsoleApplication
{
    /// <summary>
    /// Starts the Circuforge service console.
    /// </summary>
    /// <param name="services">
    /// Root application service provider.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to stop the console application.
    /// </param>
    public static async Task RunAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        var session = new ConsoleSession();

        var httpContextAccessor =
            services.GetRequiredService<IHttpContextAccessor>();

        var claimsSession =
            new ConsoleClaimsSession(httpContextAccessor);

        var loginModule =
            new LoginConsoleModule(
                services,
                session,
                claimsSession);

        var registrationModule =
            new IndustryRegistrationConsoleModule(
                services);

        var industryProfileModule =
            new IndustryProfileConsoleModule(
                services);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (!session.IsAuthenticated)
                {
                    await RunAnonymousMenuAsync(
                        loginModule,
                        registrationModule,
                        session,
                        claimsSession,
                        cancellationToken);

                    continue;
                }

                // Restore the authenticated principal in the
                // current asynchronous execution context before
                // displaying or running any authenticated module.
                claimsSession.Apply(session);

                await RunAuthenticatedMenuAsync(
                    services,
                    session,
                    claimsSession,
                    industryProfileModule,
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                ConsoleRenderer.Error(exception);
                ConsoleRenderer.Pause();
            }
        }

        claimsSession.Clear();
        session.Clear();

        Environment.SetEnvironmentVariable(
            "CIRCUFORGE_ACCESS_TOKEN",
            null);
    }

    /// <summary>
    /// Displays the menu available before authentication.
    /// </summary>
    private static async Task RunAnonymousMenuAsync(
        LoginConsoleModule loginModule,
        IndustryRegistrationConsoleModule registrationModule,
        ConsoleSession session,
        ConsoleClaimsSession claimsSession,
        CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header(
            "CIRCUFORGE SERVICE CONSOLE");

        var choice = ConsolePrompt.Menu(
            "START",
            "Exit",
            "Login",
            "Register Industry");

        switch (choice)
        {
            case 0:
                return;

            case 1:
                await loginModule.RunAsync(
                    cancellationToken);

                if (session.IsAuthenticated)
                {
                    // Login takes place inside another asynchronous
                    // method. Reapply the principal after returning
                    // to this execution context.
                    claimsSession.Apply(session);
                }

                break;

            case 2:
                await registrationModule.RunAsync();
                break;
        }
    }

    /// <summary>
    /// Selects the appropriate menu for the authenticated role.
    /// </summary>
    private static async Task RunAuthenticatedMenuAsync(
        IServiceProvider services,
        ConsoleSession session,
        ConsoleClaimsSession claimsSession,
        IndustryProfileConsoleModule industryProfileModule,
        CancellationToken cancellationToken)
    {
        RenderSessionHeader(session);

        if (session.Role.Equals(
                AuthRoles.GovernmentSuperAdmin,
                StringComparison.OrdinalIgnoreCase) ||
            session.Role.Equals(
                AuthRoles.SuperAdmin,
                StringComparison.OrdinalIgnoreCase))
        {
            await RunSuperAdminMenuAsync(
                services,
                session,
                claimsSession,
                cancellationToken);

            return;
        }

        if (session.Role.Equals(
                AuthRoles.GovernmentOfficer,
                StringComparison.OrdinalIgnoreCase) ||
            session.Role.Equals(
                AuthRoles.GovernmentUser,
                StringComparison.OrdinalIgnoreCase))
        {
            await RunGovernmentMenuAsync(
                services,
                session,
                claimsSession,
                cancellationToken);

            return;
        }

        if (IsIndustryRole(session.Role))
        {
            await RunIndustryMenuAsync(
                services,
                session,
                claimsSession,
                industryProfileModule,
                cancellationToken);

            return;
        }

        throw new UnauthorizedAccessException(
            $"The role '{session.Role}' is not supported " +
            "by the console application.");
    }

    /// <summary>
    /// Displays session information for the signed-in user.
    /// </summary>
    private static void RenderSessionHeader(
        ConsoleSession session)
    {
        ConsoleRenderer.Header(
            "CIRCUFORGE SERVICE CONSOLE");

        System.Console.ForegroundColor =
            ConsoleColor.Green;

        System.Console.WriteLine(
            "Authenticated Session");

        System.Console.ResetColor();

        System.Console.WriteLine(
            $"User         : {session.FullName}");

        System.Console.WriteLine(
            $"Email        : {session.Email}");

        System.Console.WriteLine(
            $"Role         : {session.Role}");

        System.Console.WriteLine(
            $"Organization : " +
            $"{session.IndustryId?.ToString() ?? "-"}");
    }

    /// <summary>
    /// Displays Super Admin service modules.
    /// </summary>
    private static async Task RunSuperAdminMenuAsync(
        IServiceProvider services,
        ConsoleSession session,
        ConsoleClaimsSession claimsSession,
        CancellationToken cancellationToken)
    {
        var selection = ConsolePrompt.Menu(
            "SUPER ADMIN MODULES",
            "Logout",
            "Industry Approvals - coming next",
            "Master Management - coming next",
            "User Management - coming next");

        if (selection == 0)
        {
            await EndSessionAsync(
                services,
                session,
                claimsSession,
                cancellationToken);

            return;
        }

        System.Console.ForegroundColor =
            ConsoleColor.Yellow;

        System.Console.WriteLine(
            "\nThe selected Super Admin module has not " +
            "yet been added to the CLI.");

        System.Console.ResetColor();

        ConsoleRenderer.Pause();
    }

    /// <summary>
    /// Displays Government service modules.
    /// </summary>
    private static async Task RunGovernmentMenuAsync(
        IServiceProvider services,
        ConsoleSession session,
        ConsoleClaimsSession claimsSession,
        CancellationToken cancellationToken)
    {
        var selection = ConsolePrompt.Menu(
            "GOVERNMENT MODULES",
            "Logout",
            "Government Dashboard - coming next",
            "Industry Registry - coming next",
            "Waste Monitoring - coming next",
            "Compliance - coming next",
            "Reports - coming next");

        if (selection == 0)
        {
            await EndSessionAsync(
                services,
                session,
                claimsSession,
                cancellationToken);

            return;
        }

        System.Console.ForegroundColor =
            ConsoleColor.Yellow;

        System.Console.WriteLine(
            "\nThe selected Government module has not " +
            "yet been added to the CLI.");

        System.Console.ResetColor();

        ConsoleRenderer.Pause();
    }

    /// <summary>
    /// Displays Industry service modules.
    /// </summary>
    private static async Task RunIndustryMenuAsync(
        IServiceProvider services,
        ConsoleSession session,
        ConsoleClaimsSession claimsSession,
        IndustryProfileConsoleModule industryProfileModule,
        CancellationToken cancellationToken)
    {
        if (!session.IndustryId.HasValue ||
            session.IndustryId.Value == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "The authenticated Industry role is not associated " +
                "with an Industry. Assign an IndustryId to the user " +
                "before accessing Industry services.");
        }

        var selection = ConsolePrompt.Menu(
            "INDUSTRY SERVICE MODULES",
            "Logout",
            "Industry Profile");

        switch (selection)
        {
            case 0:
                await EndSessionAsync(
                    services,
                    session,
                    claimsSession,
                    cancellationToken);

                break;

            case 1:
                // AsyncLocal-backed HttpContext can be lost when
                // returning between asynchronous methods. Restore
                // the console principal immediately before the
                // authenticated service module executes.
                claimsSession.Apply(session);

                await industryProfileModule.RunAsync(
                    session,
                    claimsSession);

                break;
        }
    }

    /// <summary>
    /// Determines whether a role belongs to the Industry portal.
    /// </summary>
    private static bool IsIndustryRole(
        string role)
    {
        return
            role.Equals(
                AuthRoles.OrganizationAdmin,
                StringComparison.OrdinalIgnoreCase) ||
            role.Equals(
                AuthRoles.OrganizationMember,
                StringComparison.OrdinalIgnoreCase) ||
            role.Equals(
                AuthRoles.IndustryAdmin,
                StringComparison.OrdinalIgnoreCase) ||
            role.Equals(
                AuthRoles.PlantUser,
                StringComparison.OrdinalIgnoreCase) ||
            role.Equals(
                AuthRoles.ComplianceOfficer,
                StringComparison.OrdinalIgnoreCase) ||
            role.Equals(
                AuthRoles.Viewer,
                StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Revokes the refresh-token session and clears all local
    /// console authentication information.
    /// </summary>
    private static async Task EndSessionAsync(
        IServiceProvider services,
        ConsoleSession session,
        ConsoleClaimsSession claimsSession,
        CancellationToken cancellationToken)
    {
        try
        {
            await LogoutAsync(
                services,
                session,
                cancellationToken);
        }
        finally
        {
            claimsSession.Clear();
            session.Clear();

            Environment.SetEnvironmentVariable(
                "CIRCUFORGE_ACCESS_TOKEN",
                null);
        }
    }

    /// <summary>
    /// Calls the existing authentication service to revoke the
    /// current refresh-token session.
    /// </summary>
    private static async Task LogoutAsync(
        IServiceProvider services,
        ConsoleSession session,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(
                session.RefreshToken))
        {
            using var scope =
                services.CreateScope();

            var authService =
                scope.ServiceProvider
                    .GetRequiredService<IAuthService>();

            await authService.LogoutAsync(
                new RefreshTokenDto
                {
                    RefreshToken =
                        session.RefreshToken
                },
                cancellationToken);
        }

        ConsoleRenderer.Success(
            "Session ended.");
    }
}
