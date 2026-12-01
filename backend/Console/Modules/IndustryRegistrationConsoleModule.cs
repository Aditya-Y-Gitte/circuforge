using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Industry;
using backend.Services.Admin;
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
        ConsoleRenderer.Instruction(
            "Complete the company, plant, and contact sections. Nothing is submitted until you confirm at the end.");
        var sectorId = await SelectSectorAsync();
        if (!sectorId.HasValue) return;

        System.Console.ForegroundColor = ConsoleColor.Yellow;
        System.Console.WriteLine("Company Information");
        System.Console.ResetColor();
        var request = new RegisterIndustryRequestDTO
        {
            CompanyName = ConsolePrompt.Required("Company name"),
            GSTIN = ConsolePrompt.Required("GSTIN"),
            CIN = ConsolePrompt.Required("CIN"),
            Email = ConsolePrompt.RequiredEmail("Company email"),
            Phone = ConsolePrompt.RequiredPhone("Company phone"),
            RegisteredAddress = ConsolePrompt.Required("Registered address"),
            SectorId = sectorId.Value,
            Website = ConsolePrompt.OptionalUrl("Website"),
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
        request.AnnualCapacity = ConsolePrompt.DecimalValue(
            "Annual capacity",
            min: 0);
        request.PlantEmployeeCount = ConsolePrompt.IntValue("Plant employee count", min: 0);
        request.Latitude = ConsolePrompt.NullableDecimal(
            "Latitude",
            min: -90,
            max: 90);
        request.Longitude = ConsolePrompt.NullableDecimal(
            "Longitude",
            min: -180,
            max: 180);

        System.Console.ForegroundColor = ConsoleColor.Yellow;
        System.Console.WriteLine("\nPrimary Contact");
        System.Console.ResetColor();
        request.ContactName = ConsolePrompt.Required("Contact name");
        request.ContactEmail = ConsolePrompt.RequiredEmail("Contact email");
        request.ContactPhone = ConsolePrompt.RequiredPhone("Contact phone");
        request.Designation = ConsolePrompt.Required("Designation");
        request.Password = ConsolePrompt.Password("Login password");
        request.ConfirmPassword = ConsolePrompt.Password("Confirm login password");
        if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The passwords do not match. Registration was not submitted.");
        }

        if (!ConsolePrompt.Confirm("Submit registration"))
        {
            ConsoleRenderer.Instruction(
                "Registration was not submitted. You can start again from the main menu.");
            ConsoleRenderer.Pause();
            return;
        }

        using var scope = _services.CreateScope();
        var result = await ConsoleRenderer.WithLoadingAsync(
            "Submitting registration",
            () => scope.ServiceProvider
                .GetRequiredService<IIndustryRegistrationService>()
                .RegisterAsync(request));
        ConsoleRenderer.Success(result.Message);
        System.Console.WriteLine($"Current status: {result.Status}");
        System.Console.WriteLine($"Application reference: {result.ApplicationReference}");
        System.Console.ForegroundColor = ConsoleColor.Yellow;
        System.Console.WriteLine($"One-time tracking secret: {result.TrackingSecret}");
        System.Console.ResetColor();
        System.Console.WriteLine(
            "Save both values securely. The tracking secret cannot be recovered, " +
            "and anyone with both values can view and update this application.");
        System.Console.WriteLine(
            "Use the primary contact email and password you set to sign in after approval. " +
            "Use Track registration to follow the review and see any rejection reason.");
        ConsoleRenderer.Pause();
    }

    private async Task<Guid?> SelectSectorAsync()
    {
        List<backend.DTOs.Admin.Sector.SectorResponse> sectors;
        using (var scope = _services.CreateScope())
        {
            sectors = await ConsoleRenderer.WithLoadingAsync(
                "Loading available sectors",
                () => scope.ServiceProvider
                    .GetRequiredService<ISectorService>()
                    .GetAllAsync());
        }

        if (sectors.Count == 0)
        {
            throw new InvalidOperationException(
                "No sectors are configured yet. Contact a platform administrator before registering an industry.");
        }

        var options = new List<string> { "Cancel registration" };
        options.AddRange(sectors.Select(sector => sector.Name));
        var selection = ConsolePrompt.Menu("SELECT SECTOR", options.ToArray());
        return selection == 0 ? null : sectors[selection - 1].Id;
    }
}
