using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Industry;
using backend.Modules.Registration.Services;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp.Modules;

public sealed class IndustryRegistrationConsoleModule
{
    private readonly IServiceProvider _services;
    public IndustryRegistrationConsoleModule(IServiceProvider services) => _services = services;

    public async Task RunAsync()
    {
        ConsoleRenderer.Header("INDUSTRY REGISTRATION");
        System.Console.ForegroundColor = ConsoleColor.Yellow;
        System.Console.WriteLine("Company Information");
        System.Console.ResetColor();
        var request = new RegisterIndustryRequestDTO
        {
            CompanyName = ConsolePrompt.Required("Company name"),
            GSTIN = ConsolePrompt.Required("GSTIN"),
            CIN = ConsolePrompt.Required("CIN"),
            Email = ConsolePrompt.Required("Company email"),
            Phone = ConsolePrompt.Required("Company phone"),
            RegisteredAddress = ConsolePrompt.Required("Registered address"),
            SectorId = ConsolePrompt.GuidValue("Sector ID"),
            Website = ConsolePrompt.Optional("Website"),
            FoundedYear = ConsolePrompt.IntValue("Founded year", min: 1800, max: DateTime.UtcNow.Year),
            EmployeeCount = ConsolePrompt.IntValue("Total employee count", min: 0),
            LogoUrl = ConsolePrompt.Optional("Logo URL")
        };

        System.Console.ForegroundColor = ConsoleColor.Yellow;
        System.Console.WriteLine("\nPrimary Plant");
        System.Console.ResetColor();
        request.PlantName = ConsolePrompt.Required("Plant name");
        request.PlantCode = ConsolePrompt.Required("Plant code");
        request.PlantType = ConsolePrompt.Required("Plant type");
        request.PlantAddress = ConsolePrompt.Required("Plant address");
        request.AnnualCapacity = ConsolePrompt.DecimalValue("Annual capacity");
        request.PlantEmployeeCount = ConsolePrompt.IntValue("Plant employee count", min: 0);
        request.Latitude = ConsolePrompt.NullableDecimal("Latitude");
        request.Longitude = ConsolePrompt.NullableDecimal("Longitude");

        System.Console.ForegroundColor = ConsoleColor.Yellow;
        System.Console.WriteLine("\nPrimary Contact");
        System.Console.ResetColor();
        request.ContactName = ConsolePrompt.Required("Contact name");
        request.ContactEmail = ConsolePrompt.Required("Contact email");
        request.ContactPhone = ConsolePrompt.Required("Contact phone");
        request.Designation = ConsolePrompt.Required("Designation");

        if (!ConsolePrompt.Confirm("Submit registration")) return;
        using var scope = _services.CreateScope();
        await scope.ServiceProvider
            .GetRequiredService<IIndustryRegistrationService>()
            .RegisterAsync(request);
        ConsoleRenderer.Success("Registration submitted with PendingApproval status.");
        ConsoleRenderer.Pause();
    }
}
