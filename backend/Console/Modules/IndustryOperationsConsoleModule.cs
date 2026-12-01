using System.Text.Json;
using backend.ConsoleApp.Authentication;
using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Analytics;
using backend.DTOs.Common;
using backend.DTOs.IndustryDocuments;
using backend.DTOs.Notifications;
using backend.DTOs.Plants;
using backend.Modules.Identity;
using backend.Security;
using backend.Services.Analytics;
using backend.Services.Industries;
using backend.Services.Notifications;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp.Modules;

public sealed class IndustryOperationsConsoleModule
{
    private readonly IServiceProvider _services;

    public IndustryOperationsConsoleModule(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public async Task RunAsync(
        ConsoleSession session,
        ConsoleClaimsSession claimsSession,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(claimsSession);

        while (true)
        {
            claimsSession.Apply(session);
            var hasIndustryAccess = HasRole(
                session,
                AuthRoles.IndustryAdmin);
            var actions = new List<string> { "Back" };
            if (hasIndustryAccess) actions.Add("Plants");
            if (hasIndustryAccess) actions.Add("Industry documents");
            if (hasIndustryAccess) actions.Add("Analytics");
            actions.Add("Notifications");
            if (hasIndustryAccess) actions.Add("Waste and marketplace");
            if (hasIndustryAccess) actions.Add("Exchange");
            if (hasIndustryAccess) actions.Add("Transactions");
            if (hasIndustryAccess) actions.Add("Compliance and reports");

            var selection = ConsolePrompt.Menu("INDUSTRY OPERATIONS", actions.ToArray());
            if (selection == 0) return;
            switch (actions[selection])
            {
                case "Plants":
                    await RunPlantsAsync(cancellationToken);
                    break;
                case "Industry documents":
                    await RunDocumentsAsync(cancellationToken);
                    break;
                case "Analytics":
                    await RunAnalyticsAsync();
                    break;
                case "Notifications":
                    await RunNotificationsAsync(cancellationToken);
                    break;
                case "Waste and marketplace":
                    await new IndustryWasteMarketplaceConsoleModule(_services)
                        .RunAsync(cancellationToken);
                    break;
                case "Exchange":
                    await new IndustryExchangeConsoleModule(_services)
                        .RunAsync(cancellationToken);
                    break;
                case "Transactions":
                    await new IndustryTransactionsConsoleModule(_services)
                        .RunAsync(cancellationToken);
                    break;
                case "Compliance and reports":
                    await new IndustryComplianceConsoleModule(_services)
                        .RunAsync(cancellationToken);
                    break;
            }
        }
    }

    private static bool HasRole(ConsoleSession session, params string[] roles) =>
        roles.Any(role => session.Role.Equals(
            role,
            StringComparison.OrdinalIgnoreCase));

    private async Task RunPlantsAsync(CancellationToken cancellationToken)
    {
        await ConsoleAuthorization.RequirePolicyAsync(
            _services,
            AuthorizationPolicies.OrganizationOperationalAccess);

        while (true)
        {
            var selection = ConsolePrompt.Menu(
                "PLANTS",
                "Back",
                "List plants",
                "Create plant",
                "Update plant");

            if (selection == 0)
            {
                return;
            }

            if (selection == 1)
            {
                var plants = await GetPlantsAsync(cancellationToken);
                await ConsoleListBrowser.BrowseAsync(
                    "INDUSTRY PLANTS",
                    plants,
                    plant => $"{plant.Name} {plant.PlantCode} {plant.PlantType} {plant.Address}",
                    RenderPlant,
                    initialPageSize: 10,
                    tableHeaders: ["#", "Name", "Code", "Type", "Status", "State", "Verification"],
                    tableRow: (plant, index) => [
                        index.ToString(),
                        plant.Name,
                        plant.PlantCode,
                        plant.PlantType,
                        plant.Status,
                        plant.State,
                        plant.IsVerified ? "Verified" : "Unverified"]);
            }
            else if (selection == 2)
            {
                await ConsoleAuthorization.RequirePolicyAsync(
                    _services,
                    AuthorizationPolicies.OrganizationAdmin);
                await CreatePlantAsync(cancellationToken);
            }
            else
            {
                await ConsoleAuthorization.RequirePolicyAsync(
                    _services,
                    AuthorizationPolicies.OrganizationAdmin);
                await UpdatePlantAsync(cancellationToken);
            }
        }
    }

    private async Task CreatePlantAsync(CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("CREATE PLANT");
        var request = new CreatePlantDto
        {
            Name = ConsolePrompt.Required("Plant name"),
            PlantCode = ConsolePrompt.Required("Plant code"),
            PlantType = ConsolePrompt.Required("Plant type"),
            Address = ConsolePrompt.Required("Address"),
            LocationId = ConsolePrompt.OptionalGuid("Location ID"),
            AnnualCapacity = ConsolePrompt.DecimalValue(
                "Annual capacity",
                min: 0.01m),
            EmployeeCount = ConsolePrompt.IntValue("Employee count", min: 0),
            Latitude = ConsolePrompt.NullableDecimal("Latitude", min: -90, max: 90),
            Longitude = ConsolePrompt.NullableDecimal("Longitude", min: -180, max: 180),
            IsPrimary = ConsolePrompt.Confirm("Set as primary plant", false)
        };
        if (!ConsolePrompt.Confirm("Create this plant"))
        {
            return;
        }

        var plant = await UsePlantServiceAsync(
            service => service.CreateForCurrentIndustryAsync(request, cancellationToken),
            "Creating plant");
        ConsoleRenderer.Success($"Plant created: {plant.Name} ({plant.PlantCode}).");
        ConsoleRenderer.Pause();
    }

    private async Task UpdatePlantAsync(CancellationToken cancellationToken)
    {
        var plants = await GetPlantsAsync(cancellationToken);
        var plant = SelectPlant(plants);
        if (plant is null)
        {
            return;
        }

        ConsoleRenderer.Header("UPDATE PLANT");
        var status = ConsolePrompt.Menu(
            "PLANT STATUS",
            "Active",
            "Inactive",
            "Maintenance",
            "Closed");
        var request = new UpdatePlantDto
        {
            Name = ConsolePrompt.Optional("Plant name", plant.Name),
            PlantType = ConsolePrompt.Optional("Plant type", plant.PlantType),
            Address = ConsolePrompt.Optional("Address", plant.Address),
            LocationId = ConsolePrompt.OptionalGuid("Location ID", plant.LocationId),
            AnnualCapacity = ConsolePrompt.DecimalValue(
                "Annual capacity",
                plant.AnnualCapacity,
                0.01m),
            EmployeeCount = ConsolePrompt.IntValue(
                "Employee count",
                plant.EmployeeCount,
                0),
            Latitude = ConsolePrompt.NullableDecimal(
                "Latitude",
                plant.Latitude,
                -90,
                90),
            Longitude = ConsolePrompt.NullableDecimal(
                "Longitude",
                plant.Longitude,
                -180,
                180),
            IsPrimary = ConsolePrompt.Confirm("Set as primary plant", plant.IsPrimary),
            Status = new[] { "Active", "Inactive", "Maintenance", "Closed" }[status]
        };
        if (!ConsolePrompt.Confirm("Apply plant changes"))
        {
            return;
        }

        var updated = await UsePlantServiceAsync(
            service => service.UpdateForCurrentIndustryAsync(
                plant.Id,
                request,
                cancellationToken),
            "Updating plant");
        ConsoleRenderer.Success($"Plant updated: {updated.Name}.");
        ConsoleRenderer.Pause();
    }

    private async Task<List<PlantDto>> GetPlantsAsync(CancellationToken cancellationToken) =>
        await UsePlantServiceAsync(
            service => service.GetCurrentIndustryPlantsAsync(cancellationToken),
            "Loading plants");

    private async Task RunDocumentsAsync(CancellationToken cancellationToken)
    {
        await ConsoleAuthorization.RequirePolicyAsync(
            _services,
            AuthorizationPolicies.OrganizationAdmin);

        while (true)
        {
            var documents = await UseIndustryDocumentServiceAsync(
                service => service.GetCurrentIndustryDocumentsAsync(),
                "Loading industry documents");
            var selection = ConsolePrompt.Menu(
                "INDUSTRY DOCUMENTS",
                "Back",
                "Browse documents",
                "Upload document",
                "Download document",
                "Delete document");
            if (selection == 0)
            {
                return;
            }

            if (selection == 1)
            {
                await ConsoleListBrowser.BrowseAsync(
                    "INDUSTRY DOCUMENTS",
                    documents,
                    document => $"{document.DocumentName} {document.DocumentType} {document.Status}",
                    RenderDocument,
                    initialPageSize: 10,
                    tableHeaders: ["#", "Document", "Type", "Status", "Size", "Expiry"],
                    tableRow: (item, index) => [
                        index.ToString(),
                        item.DocumentName,
                        item.DocumentType,
                        item.Status,
                        $"{item.FileSize:N0} bytes",
                        item.ExpiryDate?.ToString("yyyy-MM-dd") ?? "Not specified"]);
            }
            else if (selection == 2)
            {
                await UploadIndustryDocumentAsync(cancellationToken);
            }
            else if (documents.Count == 0)
            {
                System.Console.WriteLine("No documents are available.");
                ConsoleRenderer.Pause();
            }
            else
            {
                var document = SelectDocument(documents);
                if (document is null)
                {
                    continue;
                }

                if (selection == 3)
                {
                    await DownloadIndustryDocumentAsync(
                        document.Id,
                        cancellationToken);
                }
                else if (ConsolePrompt.Confirm(
                    $"Delete '{document.DocumentName}'",
                    false))
                {
                    await UseIndustryDocumentServiceAsync(
                        service => service.DeleteForCurrentIndustryAsync(
                            document.Id,
                            cancellationToken),
                        "Deleting industry document");
                    ConsoleRenderer.Success("Document deleted.");
                    ConsoleRenderer.Pause();
                }
            }
        }
    }

    private async Task UploadIndustryDocumentAsync(CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("UPLOAD INDUSTRY DOCUMENT");
        var path = ConsolePrompt.Required("File path").Trim('"');
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The selected document does not exist.", path);
        }

        var info = new FileInfo(path);
        if (info.Length == 0)
        {
            throw new InvalidOperationException("The selected document is empty.");
        }

        var documentName = ConsolePrompt.Required("Document name");
        var documentType = ConsolePrompt.Required("Document type");
        DateOnly? expiryDate = null;
        if (ConsolePrompt.Confirm("Does this document expire", false))
        {
            expiryDate = DateOnly.FromDateTime(
                ConsolePrompt.DateValue("Expiry date"));
        }

        if (!ConsolePrompt.Confirm("Upload this document"))
        {
            return;
        }

        await using var stream = File.OpenRead(path);
        var file = new FormFile(
            stream,
            0,
            stream.Length,
            "File",
            Path.GetFileName(path))
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/octet-stream"
        };
        var document = await UseIndustryDocumentServiceAsync(
            service => service.UploadForCurrentIndustryAsync(
                new UploadIndustryDocumentDto
                {
                    DocumentName = documentName,
                    DocumentType = documentType,
                    ExpiryDate = expiryDate,
                    File = file
                },
                cancellationToken),
            "Uploading industry document");
        ConsoleRenderer.Success($"Document uploaded: {document.DocumentName}.");
        ConsoleRenderer.Pause();
    }

    private async Task DownloadIndustryDocumentAsync(
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var download = await UseIndustryDocumentServiceAsync(
            service => service.OpenCurrentIndustryDocumentAsync(
                documentId,
                cancellationToken),
            "Downloading industry document");
        using (download)
        {
            var directory = Path.Combine(
                Environment.CurrentDirectory,
                "console-output",
                "industry-documents");
            Directory.CreateDirectory(directory);
            var destination = Path.Combine(
                directory,
                $"{Guid.NewGuid():N}_{Path.GetFileName(download.DownloadFileName)}");
            await using var output = File.Create(destination);
            await download.Content.CopyToAsync(output, cancellationToken);
            ConsoleRenderer.Success($"Document saved to {destination}");
        }

        ConsoleRenderer.Pause();
    }

    private async Task RunAnalyticsAsync()
    {
        await ConsoleAuthorization.RequirePolicyAsync(
            _services,
            AuthorizationPolicies.OrganizationAdmin);

        var selection = ConsolePrompt.Menu(
            "INDUSTRY ANALYTICS",
            "Back",
            "Dashboard",
            "Waste",
            "Transactions",
            "Sustainability");
        if (selection == 0)
        {
            return;
        }

        var end = DateOnly.FromDateTime(DateTime.UtcNow);
        var period = new AnalyticsPeriodDto
        {
            PeriodStart = end.AddMonths(-11).AddDays(1 - end.Day),
            PeriodEnd = end,
            GroupBy = "Month"
        };
        object analytics;
        if (selection == 1)
        {
            analytics = await UseAnalyticsServiceAsync(
                service => service.GetDashboardAsync(period),
                "Loading industry dashboard");
        }
        else if (selection == 2)
        {
            analytics = await UseAnalyticsServiceAsync(
                service => service.GetWasteAnalyticsAsync(period),
                "Loading waste analytics");
        }
        else if (selection == 3)
        {
            analytics = await UseAnalyticsServiceAsync(
                service => service.GetTransactionAnalyticsAsync(period),
                "Loading transaction analytics");
        }
        else
        {
            analytics = await UseAnalyticsServiceAsync(
                service => service.GetSustainabilityAnalyticsAsync(period),
                "Loading sustainability analytics");
        }

        ConsoleRenderer.Header("INDUSTRY ANALYTICS");
        System.Console.WriteLine(
            JsonSerializer.Serialize(
                analytics,
                new JsonSerializerOptions { WriteIndented = true }));
        ConsoleRenderer.Pause();
    }

    private async Task RunNotificationsAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var unread = await UseNotificationServiceAsync(
                service => service.GetUnreadCountAsync(),
                "Loading unread notification count");
            ConsoleRenderer.Header("NOTIFICATIONS");
            System.Console.WriteLine($"Unread notifications: {unread.UnreadCount}");
            var selection = ConsolePrompt.Menu(
                "NOTIFICATION ACTIONS",
                "Back",
                "Browse notifications",
                "Mark all as read",
                "Manage preferences");
            if (selection == 0)
            {
                return;
            }

            if (selection == 1)
            {
                await ConsolePageBrowser.BrowseAsync<NotificationDto>(
                    "NOTIFICATIONS",
                    async request => await UseNotificationServiceAsync(
                        service => service.GetCurrentUserNotificationsAsync(
                            new NotificationSearchDto
                            {
                                PageNumber = request.PageNumber,
                                PageSize = request.PageSize,
                                SearchTerm = request.SearchTerm,
                                IsArchived = false
                            }),
                        "Loading notifications"),
                    RenderNotification,
                    async notification =>
                    {
                        ConsoleRenderer.Header(notification.Title);
                        System.Console.WriteLine(notification.Message);
                        System.Console.WriteLine(
                            $"\nCategory: {notification.Category} | Severity: " +
                            $"{notification.Severity} | Priority: {notification.Priority}");
                        System.Console.WriteLine(
                            $"Received: {notification.CreatedAt.ToLocalTime():g}");
                        if (!notification.IsRead &&
                            ConsolePrompt.Confirm("Mark this notification as read"))
                        {
                            await UseNotificationServiceAsync(
                                service => service.MarkReadAsync(notification.Id),
                                "Marking notification as read");
                        }

                        ConsoleRenderer.Pause();
                    },
                    tableHeaders: ["#", "Status", "Title", "Severity", "Created"],
                    tableRow: (notification, index) => [
                        index.ToString(),
                        notification.IsRead ? "Read" : "Unread",
                        notification.Title,
                        notification.Severity.ToString(),
                        notification.CreatedAt.ToLocalTime().ToString("g")]);
            }
            else if (selection == 2)
            {
                await UseNotificationServiceAsync(
                    service => service.MarkAllReadAsync(),
                    "Marking notifications as read");
                ConsoleRenderer.Success("All notifications marked as read.");
                ConsoleRenderer.Pause();
            }
            else
            {
                await ManageNotificationPreferencesAsync();
            }
        }
    }

    private async Task ManageNotificationPreferencesAsync()
    {
        var preferences = await UseNotificationServiceAsync(
            service => service.GetPreferencesAsync(),
            "Loading notification preferences");
        if (preferences.Count == 0)
        {
            System.Console.WriteLine("No notification preferences are configured.");
            ConsoleRenderer.Pause();
            return;
        }

        ConsoleRenderer.Header("NOTIFICATION PREFERENCES");
        var updates = new List<UpdateNotificationPreferenceDto>();
        foreach (var preference in preferences)
        {
            System.Console.WriteLine($"\n{preference.NotificationType}");
            updates.Add(new UpdateNotificationPreferenceDto
            {
                NotificationType = preference.NotificationType,
                InAppEnabled = ConsolePrompt.Confirm("In-app", preference.InAppEnabled),
                EmailEnabled = ConsolePrompt.Confirm("Email", preference.EmailEnabled),
                SmsEnabled = ConsolePrompt.Confirm("SMS", preference.SmsEnabled),
                PushEnabled = ConsolePrompt.Confirm("Push", preference.PushEnabled),
                TeamsEnabled = ConsolePrompt.Confirm("Teams", preference.TeamsEnabled),
                MinimumPriority = PromptPriority(preference.MinimumPriority),
                IsEnabled = ConsolePrompt.Confirm("Enabled", preference.IsEnabled)
            });
        }

        if (!ConsolePrompt.Confirm("Save notification preferences"))
        {
            return;
        }

        await UseNotificationServiceAsync(
            service => service.UpdatePreferencesAsync(
                new UpdateNotificationPreferencesDto { Preferences = updates }),
            "Saving notification preferences");
        ConsoleRenderer.Success("Notification preferences updated.");
        ConsoleRenderer.Pause();
    }

    private static string PromptPriority(string current)
    {
        var selection = ConsolePrompt.Menu(
            $"Minimum priority (current: {current})",
            "Low",
            "Normal",
            "High",
            "Urgent");
        return new[] { "Low", "Normal", "High", "Urgent" }[selection];
    }

    private static async Task RenderNotificationAsync(NotificationDto notification)
    {
        await Task.CompletedTask;
        RenderNotification(notification, 1);
    }

    private static void RenderNotification(NotificationDto notification, int index) =>
        System.Console.WriteLine(
            $"{index}. [{(notification.IsRead ? "read" : "unread")}] " +
            $"{notification.Title} | {notification.Severity} | " +
            $"{notification.CreatedAt.ToLocalTime():g}");

    private static void RenderPlant(PlantDto plant, int index) =>
        System.Console.WriteLine(
            $"{index}. {plant.Name} ({plant.PlantCode}) | {plant.PlantType} | " +
            $"{plant.Status} | {plant.State} | {(plant.IsVerified ? "verified" : "unverified")}");

    private static void RenderDocument(IndustryDocumentDto document, int index) =>
        System.Console.WriteLine(
            $"{index}. {document.DocumentName} | {document.DocumentType} | " +
            $"{document.Status} | {document.FileSize:N0} bytes | " +
            $"expires {document.ExpiryDate?.ToString("yyyy-MM-dd") ?? "not specified"}");

    private static PlantDto? SelectPlant(IReadOnlyList<PlantDto> plants)
    {
        if (plants.Count == 0)
        {
            System.Console.WriteLine("No plants are available to update.");
            ConsoleRenderer.Pause();
            return null;
        }

        var options = new List<string> { "Back" };
        options.AddRange(plants.Select(plant => $"{plant.Name} ({plant.PlantCode})"));
        var selection = ConsolePrompt.Menu("SELECT PLANT", options.ToArray());
        return selection == 0 ? null : plants[selection - 1];
    }

    private static IndustryDocumentDto? SelectDocument(
        IReadOnlyList<IndustryDocumentDto> documents)
    {
        var options = new List<string> { "Back" };
        options.AddRange(documents.Select(document =>
            $"{document.DocumentName} ({document.DocumentType})"));
        var selection = ConsolePrompt.Menu("SELECT DOCUMENT", options.ToArray());
        return selection == 0 ? null : documents[selection - 1];
    }

    private async Task<T> UsePlantServiceAsync<T>(
        Func<IPlantService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider.GetRequiredService<IPlantService>()));
    }

    private async Task<T> UseIndustryDocumentServiceAsync<T>(
        Func<IIndustryDocumentService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<IIndustryDocumentService>()));
    }

    private async Task<T> UseAnalyticsServiceAsync<T>(
        Func<IIndustryAnalyticsService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<IIndustryAnalyticsService>()));
    }

    private async Task<T> UseNotificationServiceAsync<T>(
        Func<INotificationService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<INotificationService>()));
    }
}
