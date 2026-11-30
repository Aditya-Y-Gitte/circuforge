using backend.ConsoleApp.Authentication;
using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Exchange;
using backend.DTOs.Marketplace;
using backend.Security;
using backend.Services.Exchange;
using backend.Services.Marketplace;
using backend.Services.Masters;
using backend.Services.Admin;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp.Modules;

public sealed class IndustryExchangeConsoleModule
{
    private readonly IServiceProvider _services;

    public IndustryExchangeConsoleModule(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await ConsoleAuthorization.RequirePolicyAsync(
            _services,
            AuthorizationPolicies.OrganizationOperationalAccess);

        while (true)
        {
            var selection = ConsolePrompt.Menu(
                "INDUSTRY EXCHANGE",
                "Back",
                "Recommendations and proposals",
                "My proposals",
                "Compatibility analysis");

            switch (selection)
            {
                case 0:
                    return;
                case 1:
                    await BrowseListingsAsync(cancellationToken);
                    break;
                case 2:
                    await BrowseProposalsAsync(cancellationToken);
                    break;
                case 3:
                    await AnalyzeCompatibilityAsync(cancellationToken);
                    break;
            }
        }
    }

    private async Task BrowseListingsAsync(CancellationToken cancellationToken)
    {
        await ConsolePageBrowser.BrowseAsync<MarketplaceListingDto>(
            "YOUR LISTINGS",
            async page => await UseMarketplaceAsync(
                service => service.GetCurrentIndustryListingsAsync(
                    new MarketplaceSearchDto
                    {
                        PageNumber = page.PageNumber,
                        PageSize = page.PageSize,
                        SearchTerm = page.SearchTerm
                    }),
                "Loading your listings"),
            RenderListing,
            async listing => await BrowseMatchesAsync(listing, cancellationToken));
    }

    private async Task BrowseMatchesAsync(
        MarketplaceListingDto listing,
        CancellationToken cancellationToken)
    {
        var matches = await UseMatchServiceAsync(
            service => service.GetRecommendationsAsync(
                new ExchangeRecommendationSearchDto
                {
                    ListingId = listing.Id,
                    Limit = 100
                }),
            "Loading exchange recommendations");

        await ConsoleListBrowser.BrowseAsync(
            $"MATCHES FOR {listing.ListingCode}",
            matches,
            match => $"{match.TargetIndustryName} {match.RecommendationReason}",
            RenderMatch,
            async match =>
            {
                ConsoleRenderer.Header("EXCHANGE RECOMMENDATION");
                RenderMatch(match, 1);
                System.Console.WriteLine(
                    $"Estimated transport: {match.EstimatedTransportCost:N2}");
                System.Console.WriteLine(
                    $"Estimated carbon reduction: " +
                    $"{match.EstimatedCarbonReduction?.ToString("N2") ?? "not available"}");
                if (ConsolePrompt.Confirm("Create a proposal"))
                {
                    await CreateProposalAsync(match, cancellationToken);
                }

                ConsoleRenderer.Pause();
            },
            tableHeaders: ["#", "Target Industry", "Score", "Distance", "Confidence"],
            tableRow: (item, index) => [
                index.ToString(),
                item.TargetIndustryName,
                $"{item.CompatibilityScore}%",
                $"{item.DistanceKm:N1} km",
                item.MatchConfidence]);
    }

    private async Task CreateProposalAsync(
        ExchangeMatchDto match,
        CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("CREATE EXCHANGE PROPOSAL");
        var delivery = DateOnly.FromDateTime(
            ConsolePrompt.DateValue(
                "Proposed delivery date",
                DateTime.UtcNow.Date));
        var request = new CreateExchangeProposalDto
        {
            ProposedQuantity = ConsolePrompt.DecimalValue(
                "Proposed quantity",
                min: 0.01m,
                max: null),
            ProposedPricePerUnit = ConsolePrompt.DecimalValue(
                "Proposed price per unit",
                min: 0),
            ProposedDeliveryDate = delivery,
            PaymentTerms = ConsolePrompt.Required("Payment terms"),
            TransportResponsibility = ConsolePrompt.Required("Transport responsibility"),
            Notes = ConsolePrompt.Optional("Notes"),
            ExpiryDate = DateOnly.FromDateTime(
                ConsolePrompt.DateValue(
                    "Proposal expiry date",
                    delivery.ToDateTime(TimeOnly.MinValue)))
        };
        if (!ConsolePrompt.Confirm(
            $"Send this proposal to {match.TargetIndustryName}"))
        {
            return;
        }

        var proposal = await UseProposalServiceAsync(
            service => service.CreateAsync(match.MatchId, request),
            "Creating exchange proposal");
        ConsoleRenderer.Success(
            $"Proposal {proposal.Id} created with status {proposal.Status}.");
        ConsoleRenderer.Pause();
    }

    private async Task BrowseProposalsAsync(CancellationToken cancellationToken)
    {
        var proposals = await UseProposalServiceAsync(
            service => service.GetCurrentIndustryProposalsAsync(),
            "Loading exchange proposals");
        await ConsoleListBrowser.BrowseAsync(
            "EXCHANGE PROPOSALS",
            proposals,
            proposal => $"{proposal.SellerIndustryName} {proposal.BuyerIndustryName} {proposal.Status}",
            RenderProposal,
            async proposal =>
            {
                ConsoleRenderer.Header("EXCHANGE PROPOSAL");
                RenderProposal(proposal, 1);
                System.Console.WriteLine(
                    $"Proposed total: {proposal.ProposedTotalAmount:N2}");
                System.Console.WriteLine($"Payment terms: {proposal.PaymentTerms}");
                System.Console.WriteLine(
                    $"Transport: {proposal.TransportResponsibility}");
                System.Console.WriteLine($"Notes: {proposal.Notes ?? "-"}");

                var options = new List<string> { "Back" };
                if (string.Equals(
                    proposal.Status,
                    "Pending",
                    StringComparison.OrdinalIgnoreCase))
                {
                    options.Add("Accept proposal");
                    options.Add("Reject proposal");
                    options.Add("Withdraw proposal (creator only)");
                }
                if (string.Equals(
                    proposal.Status,
                    "Accepted",
                    StringComparison.OrdinalIgnoreCase) &&
                    !proposal.AgreementId.HasValue)
                {
                    options.Add("Create agreement");
                }
                if (proposal.AgreementId.HasValue)
                {
                    options.Add("View agreement");
                }

                var selection = ConsolePrompt.Menu(
                    "PROPOSAL ACTIONS",
                    options.ToArray());
                if (selection == 0)
                {
                    return;
                }

                if (proposal.Status.Equals(
                    "Pending",
                    StringComparison.OrdinalIgnoreCase))
                {
                    var selectedAction = options[selection];
                    var action = selectedAction.StartsWith(
                        "Accept",
                        StringComparison.Ordinal)
                        ? "Accept"
                        : selectedAction.StartsWith(
                            "Reject",
                            StringComparison.Ordinal)
                            ? "Reject"
                            : "Withdraw";
                    if (action == "Withdraw" &&
                        !ConsolePrompt.Confirm("Withdraw this proposal", false))
                    {
                        return;
                    }
                    var updated = await UseProposalServiceAsync(
                        service => service.RespondAsync(
                            proposal.Id,
                            new UpdateExchangeProposalDto
                            {
                                Action = action,
                                Notes = ConsolePrompt.Optional("Response notes")
                            }),
                        $"Submitting {action.ToLowerInvariant()} response");
                    ConsoleRenderer.Success($"Proposal status: {updated.Status}");
                }
                else if (proposal.Status.Equals(
                    "Accepted",
                    StringComparison.OrdinalIgnoreCase) &&
                    !proposal.AgreementId.HasValue)
                {
                    var agreement = await UseAgreementServiceAsync(
                        service => service.CreateFromAcceptedProposalAsync(proposal.Id),
                        "Creating exchange agreement");
                    RenderAgreement(agreement);
                    ConsoleRenderer.Success("Agreement created.");
                }
                else if (proposal.AgreementId.HasValue)
                {
                    var agreement = await UseAgreementServiceAsync(
                        service => service.GetVisibleAsync(proposal.AgreementId.Value),
                        "Loading exchange agreement");
                    RenderAgreement(agreement);
                }

                ConsoleRenderer.Pause();
            },
            tableHeaders: ["#", "Proposal", "Seller", "Buyer", "Quantity", "Status", "Expires"],
            tableRow: (item, index) => [
                index.ToString(),
                item.Id.ToString(),
                item.SellerIndustryName,
                item.BuyerIndustryName,
                item.ProposedQuantity.ToString("N2"),
                item.Status,
                item.ExpiryDate.ToString("yyyy-MM-dd")]);
    }

    private async Task AnalyzeCompatibilityAsync(CancellationToken cancellationToken)
    {
        var wasteTypes = await UseWasteTypeServiceAsync(
            service => service.GetAllAsync(),
            "Loading waste types");
        var sectors = await UseSectorServiceAsync(
            service => service.GetAllAsync(),
            "Loading sectors");
        if (wasteTypes.Count == 0 || sectors.Count == 0)
        {
            throw new InvalidOperationException(
                "Compatibility analysis requires configured waste types and sectors.");
        }

        var wasteOptions = new List<string> { "Back" };
        wasteOptions.AddRange(wasteTypes.Select(item => item.Name));
        var wasteIndex = ConsolePrompt.Menu(
            "SELECT SOURCE WASTE TYPE",
            wasteOptions.ToArray());
        if (wasteIndex == 0) return;
        var sectorOptions = new List<string> { "Back" };
        sectorOptions.AddRange(sectors.Select(item => item.Name));
        var sectorIndex = ConsolePrompt.Menu(
            "SELECT TARGET SECTOR",
            sectorOptions.ToArray());
        if (sectorIndex == 0) return;
        var result = await UseMatchServiceAsync(
            service => service.AnalyzeCompatibilityAsync(
                new CompatibilityRequestDto
                {
                    SourceWasteTypeId = wasteTypes[wasteIndex - 1].Id,
                    TargetIndustrySectorId = sectors[sectorIndex - 1].Id
                }),
            "Analyzing material compatibility");
        ConsoleRenderer.Header("COMPATIBILITY ANALYSIS");
        System.Console.WriteLine($"Score: {result.CompatibilityScore}%");
        System.Console.WriteLine($"Recommendation: {result.Recommendation}");
        System.Console.WriteLine($"Evidence: {result.EvidenceBasis}");
        System.Console.WriteLine("\nConditions");
        foreach (var condition in result.Conditions)
        {
            System.Console.WriteLine($"- {condition}");
        }

        ConsoleRenderer.Pause();
    }

    private async Task<T> UseMarketplaceAsync<T>(
        Func<IMarketplaceListingService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<IMarketplaceListingService>()));
    }

    private async Task<T> UseMatchServiceAsync<T>(
        Func<IExchangeMatchService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<IExchangeMatchService>()));
    }

    private async Task<T> UseProposalServiceAsync<T>(
        Func<IExchangeProposalService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<IExchangeProposalService>()));
    }

    private async Task<T> UseAgreementServiceAsync<T>(
        Func<IExchangeAgreementService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<IExchangeAgreementService>()));
    }

    private async Task<T> UseWasteTypeServiceAsync<T>(
        Func<IWasteTypeService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<IWasteTypeService>()));
    }

    private async Task<T> UseSectorServiceAsync<T>(
        Func<ISectorService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<ISectorService>()));
    }

    private static void RenderListing(MarketplaceListingDto listing, int index) =>
        System.Console.WriteLine(
            $"{index}. {listing.Title} | {listing.WasteTypeName} | " +
            $"{listing.AvailableQuantity} {listing.UnitSymbol} | " +
            $"{listing.Status} | {listing.Id}");

    private static void RenderMatch(ExchangeMatchDto match, int index) =>
        System.Console.WriteLine(
            $"{index}. {match.TargetIndustryName} | score {match.CompatibilityScore}% | " +
            $"{match.DistanceKm:N1} km | {match.MatchConfidence}");

    private static void RenderProposal(ExchangeProposalDto proposal, int index) =>
        System.Console.WriteLine(
            $"{index}. {proposal.Id} | {proposal.SellerIndustryName} → " +
            $"{proposal.BuyerIndustryName} | {proposal.ProposedQuantity} | " +
            $"{proposal.Status} | expires {proposal.ExpiryDate:yyyy-MM-dd}");

    private static void RenderAgreement(ExchangeAgreementDto agreement)
    {
        ConsoleRenderer.Header("EXCHANGE AGREEMENT");
        System.Console.WriteLine($"Agreement: {agreement.AgreementNumber}");
        System.Console.WriteLine($"Status: {agreement.Status}");
        System.Console.WriteLine($"Quantity: {agreement.ApprovedQuantity}");
        System.Console.WriteLine($"Price per unit: {agreement.ApprovedPricePerUnit:N2}");
        System.Console.WriteLine($"Contract value: {agreement.ContractValue:N2}");
        System.Console.WriteLine($"Effective: {agreement.EffectiveDate:yyyy-MM-dd}");
    }
}
