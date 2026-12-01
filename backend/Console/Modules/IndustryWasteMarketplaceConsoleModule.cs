using backend.ConsoleApp.Authentication;
using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Admin.Unit;
using backend.DTOs.Favorites;
using backend.DTOs.Inquiries;
using backend.DTOs.Marketplace;
using backend.DTOs.MaterialPassports;
using backend.DTOs.WasteCertificates;
using backend.DTOs.WasteInventory;
using backend.DTOs.Plants;
using backend.Security;
using backend.Services.Admin;
using backend.Services.Industries;
using backend.Services.Marketplace;
using backend.Services.Masters;
using backend.Services.Waste;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp.Modules;

public sealed class IndustryWasteMarketplaceConsoleModule
{
    private readonly IServiceProvider _services;

    public IndustryWasteMarketplaceConsoleModule(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await ConsoleAuthorization.RequirePolicyAsync(
            _services,
            AuthorizationPolicies.OrganizationOperationalAccess);

        while (true)
        {
            var selection = ConsolePrompt.Menu(
                "WASTE AND MARKETPLACE",
                "Back",
                "Waste inventory",
                "Marketplace",
                "Favorites");
            switch (selection)
            {
                case 0:
                    return;
                case 1:
                    await RunInventoryAsync(cancellationToken);
                    break;
                case 2:
                    await RunMarketplaceAsync(cancellationToken);
                    break;
                case 3:
                    await RunFavoritesAsync(cancellationToken);
                    break;
            }
        }
    }

    private async Task RunInventoryAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var selection = ConsolePrompt.Menu(
                "WASTE INVENTORY",
                "Back",
                "Browse inventory",
                "Create inventory");
            if (selection == 0) return;
            if (selection == 2)
            {
                await ConsoleAuthorization.RequirePolicyAsync(
                    _services,
                    AuthorizationPolicies.OrganizationAdmin);
                await CreateInventoryAsync(cancellationToken);
                continue;
            }

            await ConsolePageBrowser.BrowseAsync<WasteInventoryDto>(
                "WASTE INVENTORY",
                async page => await UseAsync<IWasteInventoryService, backend.DTOs.Common.PaginationResponseDto<WasteInventoryDto>>(
                    service => service.GetCurrentIndustryInventoryAsync(
                        new WasteInventorySearchDto
                        {
                            PageNumber = page.PageNumber,
                            PageSize = page.PageSize,
                            SearchTerm = page.SearchTerm
                        },
                        cancellationToken),
                    "Loading waste inventory"),
                RenderInventory,
                async inventory => await ShowInventoryAsync(inventory, cancellationToken),
                tableHeaders: ["#", "Inventory", "Waste Type", "Available", "Unit", "Status"],
                tableRow: (item, index) => [
                    index.ToString(),
                    item.InventoryCode,
                    item.WasteTypeName,
                    item.AvailableQuantity.ToString("N2"),
                    item.UnitSymbol ?? "-",
                    item.Status]);
        }
    }

    private async Task CreateInventoryAsync(CancellationToken cancellationToken)
    {
        var plants = await UseAsync<IPlantService, List<PlantDto>>(
            service => service.GetCurrentIndustryPlantsAsync(cancellationToken),
            "Loading plants");
        var wasteTypes = await UseAsync<IWasteTypeService, List<backend.DTOs.Masters.WasteTypes.WasteTypeDto>>(
            service => service.GetAllAsync(),
            "Loading waste types");
        var units = await UseAsync<IUnitService, List<UnitResponse>>(
            service => service.GetAllAsync(),
            "Loading units");
        if (plants.Count == 0 || wasteTypes.Count == 0 || units.Count == 0)
        {
            throw new InvalidOperationException(
                "Creating inventory requires at least one plant, waste type, and unit.");
        }

        var plant = Select("SELECT PLANT", plants, x => $"{x.Name} ({x.PlantCode})");
        var wasteType = Select("SELECT WASTE TYPE", wasteTypes, x => x.Name);
        var unit = Select("SELECT UNIT", units, x => $"{x.Name} ({x.Symbol ?? x.Code})");
        if (plant is null || wasteType is null || unit is null) return;
        ConsoleRenderer.Header("CREATE WASTE INVENTORY");
        var request = new CreateWasteInventoryDto
        {
            PlantId = plant.Id,
            WasteTypeId = wasteType.Id,
            UnitId = unit.Id,
            Quantity = ConsolePrompt.DecimalValue("Quantity", min: 0.01m),
            PricePerUnit = ConsolePrompt.DecimalValue("Price per unit", min: 0),
            AvailableFrom = DateOnly.FromDateTime(
                ConsolePrompt.DateValue("Available from", DateTime.UtcNow.Date)),
            Classification = ConsolePrompt.Required("Classification"),
            Description = ConsolePrompt.Optional("Description"),
            StorageLocation = ConsolePrompt.Optional("Storage location")
        };
        if (!ConsolePrompt.Confirm("Create inventory record")) return;
        var created = await UseAsync<IWasteInventoryService, WasteInventoryDto>(
            service => service.CreateInventoryAsync(request, cancellationToken),
            "Creating waste inventory");
        ConsoleRenderer.Success(
            $"Inventory {created.InventoryCode} created with {created.AvailableQuantity} available.");
        ConsoleRenderer.Pause();
    }

    private async Task ShowInventoryAsync(
        WasteInventoryDto inventory,
        CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header($"INVENTORY {inventory.InventoryCode}");
        System.Console.WriteLine(
            $"{inventory.WasteTypeName} | {inventory.Quantity} {inventory.UnitSymbol}");
        System.Console.WriteLine(
            $"Available {inventory.AvailableQuantity} | reserved {inventory.ReservedQuantity}");
        System.Console.WriteLine(
            $"Plant {inventory.PlantName} | status {inventory.Status}");
        System.Console.WriteLine($"Available from {inventory.AvailableFrom:yyyy-MM-dd}");
        var options = new List<string> { "Back", "View material passport" };
        var isAdmin = await IsOrganizationAdminAsync();
        if (isAdmin)
        {
            options.Add("Create or update material passport");
            options.Add("Upload certificate");
        }

        var selection = ConsolePrompt.Menu("INVENTORY ACTIONS", options.ToArray());
        if (selection == 1)
        {
            await ShowPassportAsync(inventory.Id);
        }
        else if (isAdmin && selection == 2)
        {
            await EditPassportAsync(inventory.Id);
        }
        else if (isAdmin && selection == 3)
        {
            await UploadCertificateAsync(inventory.Id, cancellationToken);
        }
    }

    private async Task ShowPassportAsync(Guid inventoryId)
    {
        var passport = await UseAsync<IMaterialPassportService, MaterialPassportDto?>(
            service => service.GetForInventoryAsync(inventoryId),
            "Loading material passport");
        ConsoleRenderer.Header("MATERIAL PASSPORT");
        if (passport is null)
        {
            System.Console.WriteLine("No material passport is available.");
        }
        else
        {
            System.Console.WriteLine(
                System.Text.Json.JsonSerializer.Serialize(
                    passport,
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        }
        ConsoleRenderer.Pause();
    }

    private async Task EditPassportAsync(Guid inventoryId)
    {
        var current = await UseAsync<IMaterialPassportService, MaterialPassportDto?>(
            service => service.GetForInventoryAsync(inventoryId),
            "Loading material passport");
        var source = current?.SourceProcess;
        var composition = current?.Composition;
        var request = new CreateMaterialPassportDto
        {
            SourceProcess = ConsolePrompt.Optional("Source process", source),
            Composition = ConsolePrompt.Optional("Composition", composition),
            PurityPercentage = ConsolePrompt.DecimalValue(
                "Purity percentage",
                current?.PurityPercentage ?? 0,
                0,
                100),
            MoisturePercentage = ConsolePrompt.DecimalValue(
                "Moisture percentage",
                current?.MoisturePercentage ?? 0,
                0,
                100),
            CarbonFootprint = ConsolePrompt.NullableDecimal(
                "Carbon footprint",
                current?.CarbonFootprint,
                0),
            EnvironmentalImpact = ConsolePrompt.Optional(
                "Environmental impact",
                current?.EnvironmentalImpact),
            RecommendedUseCases = ConsolePrompt.Optional(
                "Recommended use cases",
                current?.RecommendedUseCases),
            HandlingInstructions = ConsolePrompt.Optional(
                "Handling instructions",
                current?.HandlingInstructions),
            StorageRequirements = ConsolePrompt.Optional(
                "Storage requirements",
                current?.StorageRequirements),
            Remarks = ConsolePrompt.Optional("Remarks", current?.Remarks)
        };
        if (!ConsolePrompt.Confirm(
            current is null ? "Create material passport" : "Update material passport"))
        {
            return;
        }

        if (current is null)
        {
            await UseAsync<IMaterialPassportService, MaterialPassportDto>(
                service => service.CreateForInventoryAsync(inventoryId, request),
                "Creating material passport");
        }
        else
        {
            var update = new UpdateMaterialPassportDto
            {
                SourceProcess = request.SourceProcess,
                Composition = request.Composition,
                PurityPercentage = request.PurityPercentage,
                MoisturePercentage = request.MoisturePercentage,
                CarbonFootprint = request.CarbonFootprint,
                EnvironmentalImpact = request.EnvironmentalImpact,
                RecommendedUseCases = request.RecommendedUseCases,
                HandlingInstructions = request.HandlingInstructions,
                StorageRequirements = request.StorageRequirements,
                Remarks = request.Remarks
            };
            await UseAsync<IMaterialPassportService, MaterialPassportDto>(
                service => service.UpdateForInventoryAsync(inventoryId, update),
                "Updating material passport");
        }
        ConsoleRenderer.Success("Material passport saved.");
        ConsoleRenderer.Pause();
    }

    private async Task UploadCertificateAsync(Guid inventoryId, CancellationToken cancellationToken)
    {
        var path = ConsolePrompt.Required("Certificate file path").Trim('"');
        if (!File.Exists(path)) throw new FileNotFoundException("Certificate file not found.", path);
        await using var stream = File.OpenRead(path);
        var file = new FormFile(stream, 0, stream.Length, "File", Path.GetFileName(path))
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/octet-stream"
        };
        var issued = DateOnly.FromDateTime(ConsolePrompt.DateValue("Issue date"));
        DateOnly? expiry = ConsolePrompt.Confirm("Has an expiry date", false)
            ? DateOnly.FromDateTime(ConsolePrompt.DateValue("Expiry date", issued.ToDateTime(TimeOnly.MinValue)))
            : null;
        var request = new UploadWasteCertificateDto
        {
            CertificateName = ConsolePrompt.Required("Certificate name"),
            CertificateNumber = ConsolePrompt.Required("Certificate number"),
            CertificateType = ConsolePrompt.Required("Certificate type"),
            LaboratoryName = ConsolePrompt.Required("Laboratory name"),
            IssueDate = issued,
            ExpiryDate = expiry,
            IsBuyerVisible = ConsolePrompt.Confirm("Visible to buyers"),
            Remarks = ConsolePrompt.Optional("Remarks"),
            File = file
        };
        if (!ConsolePrompt.Confirm("Upload this certificate")) return;
        var certificate = await UseAsync<IWasteCertificateService, WasteCertificateDto>(
            service => service.UploadForCurrentIndustryAsync(inventoryId, request, cancellationToken),
            "Uploading waste certificate");
        ConsoleRenderer.Success($"Certificate uploaded: {certificate.CertificateName}.");
        ConsoleRenderer.Pause();
    }

    private async Task RunMarketplaceAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var selection = ConsolePrompt.Menu(
                "MARKETPLACE",
                "Back",
                "Browse published listings",
                "Create listing",
                "Manage my listings");
            if (selection == 0) return;
            if (selection == 1)
            {
                await ConsolePageBrowser.BrowseAsync<MarketplaceListingDto>(
                    "MARKETPLACE LISTINGS",
                    async page => await UseAsync<IMarketplaceListingService, MarketplaceListResponseDto>(
                        service => service.BrowseAsync(new MarketplaceSearchDto
                        {
                            PageNumber = page.PageNumber,
                            PageSize = page.PageSize,
                            SearchTerm = page.SearchTerm
                        }),
                        "Loading marketplace listings"),
                    RenderListing,
                    async listing => await ViewListingAsync(listing, cancellationToken),
                    tableHeaders: ["#", "Listing", "Title", "Waste Type", "Available", "Unit", "Price", "Status"],
                    tableRow: (item, index) => [
                        index.ToString(),
                        item.ListingCode,
                        item.Title,
                        item.WasteTypeName,
                        item.AvailableQuantity.ToString("N2"),
                        item.UnitSymbol ?? "-",
                        item.PricePerUnit.ToString("N2"),
                        item.Status]);
            }
            else if (selection == 2)
            {
                await ConsoleAuthorization.RequirePolicyAsync(_services, AuthorizationPolicies.OrganizationAdmin);
                await CreateListingAsync(cancellationToken);
            }
            else
            {
                await ConsoleAuthorization.RequirePolicyAsync(_services, AuthorizationPolicies.OrganizationAdmin);
                await ManageListingsAsync(cancellationToken);
            }
        }
    }

    private async Task CreateListingAsync(CancellationToken cancellationToken)
    {
        var inventory = await UseAsync<IWasteInventoryService, backend.DTOs.Common.PaginationResponseDto<WasteInventoryDto>>(
            service => service.GetCurrentIndustryInventoryAsync(
                new WasteInventorySearchDto { PageNumber = 1, PageSize = 100 },
                cancellationToken),
            "Loading available inventory");
        if (inventory.Items.Count == 0)
        {
            System.Console.WriteLine("Create waste inventory before publishing a listing.");
            ConsoleRenderer.Pause();
            return;
        }
        var selected = Select("SELECT INVENTORY", inventory.Items, x => $"{x.InventoryCode} | {x.WasteTypeName} | {x.AvailableQuantity} {x.UnitSymbol}");
        if (selected is null) return;
        var publish = DateOnly.FromDateTime(ConsolePrompt.DateValue("Publish date", DateTime.UtcNow.Date));
        var request = new CreateMarketplaceListingDto
        {
            WasteInventoryId = selected.Id,
            Title = ConsolePrompt.Required("Listing title"),
            Description = ConsolePrompt.Required("Description"),
            AvailableQuantity = ConsolePrompt.DecimalValue("Available quantity", min: 0.01m, max: selected.AvailableQuantity),
            PricePerUnit = ConsolePrompt.DecimalValue("Price per unit", min: 0),
            MinimumOrderQuantity = ConsolePrompt.DecimalValue("Minimum order quantity", min: 0.01m),
            PublishDate = publish,
            ExpiryDate = DateOnly.FromDateTime(ConsolePrompt.DateValue("Expiry date", publish.ToDateTime(TimeOnly.MinValue))),
            PublishImmediately = ConsolePrompt.Confirm("Publish immediately")
        };
        var created = await UseAsync<IMarketplaceListingService, MarketplaceListingDto>(
            service => service.CreateOwnedListingAsync(request),
            "Creating marketplace listing");
        ConsoleRenderer.Success($"Listing created: {created.ListingCode} ({created.Status}).");
        ConsoleRenderer.Pause();
    }

    private async Task ManageListingsAsync(CancellationToken cancellationToken)
    {
        await ConsolePageBrowser.BrowseAsync<MarketplaceListingDto>(
            "YOUR MARKETPLACE LISTINGS",
            async page => await UseAsync<IMarketplaceListingService, MarketplaceListResponseDto>(
                service => service.GetCurrentIndustryListingsAsync(
                    new MarketplaceSearchDto
                    {
                        PageNumber = page.PageNumber,
                        PageSize = page.PageSize,
                        SearchTerm = page.SearchTerm
                    }),
                "Loading your listings"),
            RenderListing,
            async listing =>
            {
                var selection = ConsolePrompt.Menu(
                    "LISTING ACTIONS",
                    "Back",
                    "Update listing",
                    "Change status",
                    "View inquiries");
                if (selection == 1)
                {
                    var details = await UseAsync<IMarketplaceListingService, MarketplaceListingDetailsDto>(
                        service => service.GetVisibleDetailsAsync(listing.Id),
                        "Loading listing");
                    var update = new UpdateMarketplaceListingDto
                    {
                        Title = ConsolePrompt.Optional("Title", details.Title),
                        Description = ConsolePrompt.Optional("Description", details.Description),
                        AvailableQuantity = ConsolePrompt.DecimalValue(
                            "Available quantity", details.AvailableQuantity, 0.01m),
                        PricePerUnit = ConsolePrompt.DecimalValue(
                            "Price per unit", details.PricePerUnit, 0),
                        MinimumOrderQuantity = ConsolePrompt.DecimalValue(
                            "Minimum order quantity", details.MinimumOrderQuantity, 0.01m),
                        ExpiryDate = DateOnly.FromDateTime(ConsolePrompt.DateValue(
                            "Expiry date", DateTime.UtcNow.Date))
                    };
                    await UseAsync<IMarketplaceListingService, MarketplaceListingDto>(
                        service => service.UpdateOwnedListingAsync(listing.Id, update),
                        "Updating listing");
                    ConsoleRenderer.Success("Listing updated.");
                }
                else if (selection == 2)
                {
                    var statuses = listing.Status switch
                    {
                        "Draft" => new[] { "Published", "Archived" },
                        "Published" => new[] { "Reserved", "Expired", "Archived" },
                        "Reserved" => new[] { "Published", "Sold", "Archived" },
                        _ => Array.Empty<string>()
                    };
                    if (statuses.Length == 0)
                    {
                        System.Console.WriteLine(
                            $"No status changes are available from {listing.Status}.");
                        ConsoleRenderer.Pause();
                        return;
                    }
                    var status = statuses[ConsolePrompt.Menu("NEW LISTING STATUS", statuses)];
                    var result = await UseAsync<IMarketplaceListingService, ListingStatusResultDto>(
                        service => service.ChangeOwnedStatusAsync(
                            listing.Id,
                            new ChangeMarketplaceListingStatusDto
                            {
                                Status = status,
                                Reason = ConsolePrompt.Optional("Reason")
                            },
                            cancellationToken),
                        "Changing listing status");
                    ConsoleRenderer.Success($"Listing status: {result.Status}");
                }
                else if (selection == 3)
                {
                    var inquiries = await UseAsync<IMarketplaceInquiryService, List<MarketplaceInquiryDto>>(
                        service => service.GetForOwnedListingAsync(listing.Id),
                        "Loading listing inquiries");
                    foreach (var inquiry in inquiries)
                    {
                        System.Console.WriteLine(
                            $"- {inquiry.CompanyName}: {inquiry.RequestedQuantity} | " +
                            $"{inquiry.Status} | {inquiry.Message}");
                    }
                }
                ConsoleRenderer.Pause();
            },
            tableHeaders: ["#", "Listing", "Title", "Waste Type", "Available", "Unit", "Price", "Status"],
            tableRow: (item, index) => [
                index.ToString(),
                item.ListingCode,
                item.Title,
                item.WasteTypeName,
                item.AvailableQuantity.ToString("N2"),
                item.UnitSymbol ?? "-",
                item.PricePerUnit.ToString("N2"),
                item.Status]);
    }

    private async Task ViewListingAsync(MarketplaceListingDto listing, CancellationToken cancellationToken)
    {
        var details = await UseAsync<IMarketplaceListingService, MarketplaceListingDetailsDto>(
            service => service.GetVisibleDetailsAsync(listing.Id),
            "Loading listing details");
        ConsoleRenderer.Header("MARKETPLACE LISTING");
        System.Console.WriteLine($"{details.Title} ({details.ListingCode})");
        System.Console.WriteLine($"{details.Description}\n");
        System.Console.WriteLine(
            $"{details.WasteTypeName} | {details.AvailableQuantity} {details.UnitSymbol} | " +
            $"{details.PricePerUnit:N2} per unit");
        System.Console.WriteLine(
            $"Seller: {details.SellerIndustryName} | Plant: {details.PlantName}");
        if (details.Certificates.Count > 0)
        {
            System.Console.WriteLine("\nBuyer-visible certificates");
            foreach (var certificate in details.Certificates)
            {
                System.Console.WriteLine(
                    $"- {certificate.CertificateName} | {certificate.CertificateNumber} | " +
                    $"{certificate.Status}");
            }
        }
        var actions = new List<string>
        {
            "Back",
            "Add to favorites",
            "Send inquiry"
        };
        if (details.Certificates.Count > 0)
        {
            actions.Add("Download certificate");
        }
        var selection = ConsolePrompt.Menu(
            "LISTING ACTIONS",
            actions.ToArray());
        if (selection == 1)
        {
            await UseAsync<IFavoriteListingService, AddFavoriteResultDto>(
                service => service.AddFavoriteAsync(details.Id),
                "Adding favorite");
            ConsoleRenderer.Success("Listing added to favorites.");
        }
        else if (selection == 2)
        {
            var request = new CreateMarketplaceInquiryDto
            {
                Message = ConsolePrompt.Required("Inquiry message"),
                RequestedQuantity = ConsolePrompt.DecimalValue(
                    "Requested quantity", min: 0.01m, max: details.AvailableQuantity),
                OfferedPricePerUnit = ConsolePrompt.NullableDecimal(
                    "Optional offered price", min: 0)
            };
            await UseAsync<IMarketplaceInquiryService, MarketplaceInquiryDto>(
                service => service.CreateAsync(details.Id, request),
                "Sending marketplace inquiry");
            ConsoleRenderer.Success("Inquiry sent.");
        }
        else if (selection == 3 && details.Certificates.Count > 0)
        {
            var certificateOptions = details.Certificates
                .Select(x => $"{x.CertificateName} ({x.CertificateNumber})")
                .ToArray();
            var certificate = details.Certificates[
                ConsolePrompt.Menu("SELECT CERTIFICATE", certificateOptions)];
            var download = await UseAsync<IWasteCertificateService, StoredWasteCertificateDownloadDto>(
                service => service.OpenVisibleAsync(certificate.Id, cancellationToken),
                "Downloading waste certificate");
            using (download)
            {
                var directory = Path.Combine(
                    Environment.CurrentDirectory,
                    "console-output",
                    "waste-certificates");
                Directory.CreateDirectory(directory);
                var path = Path.Combine(
                    directory,
                    $"{Guid.NewGuid():N}_{Path.GetFileName(download.DownloadFileName)}");
                await using var output = File.Create(path);
                await download.Content.CopyToAsync(output, cancellationToken);
                ConsoleRenderer.Success($"Certificate saved to {path}");
            }
        }
        ConsoleRenderer.Pause();
    }

    private async Task RunFavoritesAsync(CancellationToken cancellationToken)
    {
        var favorites = await UseAsync<IFavoriteListingService, FavoriteListResponseDto>(
            service => service.GetCurrentUserFavoritesAsync(),
            "Loading favorite listings");
        await ConsoleListBrowser.BrowseAsync(
            "FAVORITE LISTINGS",
            favorites.Items,
            favorite => $"{favorite.Listing.Title} {favorite.Listing.ListingCode}",
            (favorite, index) => RenderListing(favorite.Listing, index),
            async favorite => await ViewListingAsync(favorite.Listing, cancellationToken));
    }

    private async Task<T> UseAsync<TService, T>(
        Func<TService, Task<T>> action,
        string operation)
        where TService : notnull
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider.GetRequiredService<TService>()));
    }

    private async Task<bool> IsOrganizationAdminAsync()
    {
        try
        {
            await ConsoleAuthorization.RequirePolicyAsync(
                _services,
                AuthorizationPolicies.OrganizationAdmin);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static T? Select<T>(string title, IReadOnlyList<T> items, Func<T, string> label)
        where T : class
    {
        var options = new List<string> { "Back" };
        options.AddRange(items.Select(label));
        var selection = ConsolePrompt.Menu(title, options.ToArray());
        return selection == 0 ? null : items[selection - 1];
    }

    private static void RenderInventory(WasteInventoryDto item, int index) =>
        System.Console.WriteLine(
            $"{index}. {item.InventoryCode} | {item.WasteTypeName} | " +
            $"{item.AvailableQuantity} {item.UnitSymbol} | {item.Status}");

    private static void RenderListing(MarketplaceListingDto item, int index) =>
        System.Console.WriteLine(
            $"{index}. {item.ListingCode} | {item.Title} | {item.WasteTypeName} | " +
            $"{item.AvailableQuantity} {item.UnitSymbol} | {item.PricePerUnit:N2} | {item.Status}");
}
