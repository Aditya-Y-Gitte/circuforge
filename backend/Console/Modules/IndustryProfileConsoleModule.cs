using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.ConsoleApp.Authentication;
using backend.DTOs.ContactPersons;
using backend.DTOs.ESGProfiles;
using backend.DTOs.Industry;
using backend.Services.Industries;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp.Modules;

public sealed class IndustryProfileConsoleModule
{

    private readonly IServiceProvider _services;

    public IndustryProfileConsoleModule(
        IServiceProvider services)
    {
        _services = services
            ?? throw new ArgumentNullException(
                nameof(services));
    }

    public async Task RunAsync(
        ConsoleSession session,
        ConsoleClaimsSession claimsSession)
    {
        
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(claimsSession);

        while (true)
        {
            var option = ConsolePrompt.Menu(
                "INDUSTRY PROFILE",
                "Back",
                "View profile",
                "Update profile");

            if (option == 0)
            {
                return;
            }

            // Recreate the claims principal in the current
            // asynchronous execution context immediately before
            // resolving an authenticated service.
            claimsSession.Apply(session);
            await ConsoleAuthorization.RequirePolicyAsync(
                _services,
                backend.Security.AuthorizationPolicies.OrganizationAdmin);

            using var scope =
                _services.CreateScope();

            var service = scope.ServiceProvider
                .GetRequiredService<IIndustryService>();

            if (option == 1)
            {
                ConsoleRenderer.Header(
                    "INDUSTRY PROFILE");

                var profile = await ConsoleRenderer.WithLoadingAsync(
                    "Loading industry profile",
                    () => service.GetCurrentProfileAsync());

                ConsoleRenderer.Profile(profile);
                ConsoleRenderer.Pause();

                continue;
            }

            await UpdateAsync(service);
        }
    }

    private static async Task UpdateAsync(IIndustryService service)
    {
        ConsoleRenderer.Header("UPDATE INDUSTRY PROFILE");
        var current = await ConsoleRenderer.WithLoadingAsync(
            "Loading current profile",
            () => service.GetCurrentProfileAsync());
        ConsoleRenderer.Profile(current);
        System.Console.WriteLine("\nPress Enter to keep each current value.");

        var dto = new UpdateIndustryProfileDto
        {
            CompanyName = ConsolePrompt.Optional("Company name", current.CompanyName),
            Email = ConsolePrompt.OptionalEmail("Email", current.Email),
            Phone = ConsolePrompt.OptionalPhone("Phone", current.Phone),
            Website = ConsolePrompt.OptionalUrl("Website", current.Website),
            RegisteredAddress = ConsolePrompt.Optional("Registered address", current.RegisteredAddress),
            EmployeeCount = ConsolePrompt.IntValue("Employee count", current.EmployeeCount, 0),
            LogoUrl = ConsolePrompt.Optional("Logo URL", current.LogoUrl)
        };

        if (current.PrimaryContact is not null)
        {
            dto.PrimaryContact = new UpdatePrimaryContactDto
            {
                ContactPersonId = current.PrimaryContact.Id,
                FullName = ConsolePrompt.Optional("Primary contact name", current.PrimaryContact.FullName),
                Designation = ConsolePrompt.Optional("Primary contact designation", current.PrimaryContact.Designation),
                Email = ConsolePrompt.OptionalEmail(
                    "Primary contact email",
                    current.PrimaryContact.Email),
                Phone = ConsolePrompt.OptionalPhone(
                    "Primary contact phone",
                    current.PrimaryContact.Phone)
            };
        }

        if (current.ESGProfile is not null && ConsolePrompt.Confirm("Update ESG profile", false))
        {
            var esg = current.ESGProfile;
            dto.ESGProfile = new UpdateESGProfileDto
            {
                ReportingYear = ConsolePrompt.IntValue("Reporting year", esg.ReportingYear, 2000, 2100),
                NetZeroTargetYear = ConsolePrompt.IntValue("Net-zero target year", esg.NetZeroTargetYear, 2000, 2100),
                WasteRecoveryTarget = ConsolePrompt.DecimalValue(
                    "Waste recovery target",
                    esg.WasteRecoveryTarget,
                    0,
                    100),
                WasteRecoveryActual = ConsolePrompt.DecimalValue(
                    "Waste recovery actual",
                    esg.WasteRecoveryActual,
                    0,
                    100),
                CarbonReductionTarget = ConsolePrompt.DecimalValue(
                    "Carbon reduction target",
                    esg.CarbonReductionTarget,
                    0,
                    100),
                CarbonReductionActual = ConsolePrompt.DecimalValue(
                    "Carbon reduction actual",
                    esg.CarbonReductionActual,
                    0,
                    100),
                RenewableEnergyTarget = ConsolePrompt.DecimalValue(
                    "Renewable energy target",
                    esg.RenewableEnergyTarget,
                    0,
                    100),
                RenewableEnergyActual = ConsolePrompt.DecimalValue(
                    "Renewable energy actual",
                    esg.RenewableEnergyActual,
                    0,
                    100),
                WaterRecyclingTarget = ConsolePrompt.DecimalValue(
                    "Water recycling target",
                    esg.WaterRecyclingTarget,
                    0,
                    100),
                WaterRecyclingActual = ConsolePrompt.DecimalValue(
                    "Water recycling actual",
                    esg.WaterRecyclingActual,
                    0,
                    100),
                Remarks = ConsolePrompt.Optional("ESG remarks", esg.Remarks)
            };
        }

        if (!ConsolePrompt.Confirm("Apply profile changes")) return;
        var updated = await ConsoleRenderer.WithLoadingAsync(
            "Updating industry profile",
            () => service.UpdateCurrentProfileAsync(dto));
        ConsoleRenderer.Success("Industry profile updated.");
        ConsoleRenderer.Profile(updated);
        ConsoleRenderer.Pause();
    }
}
