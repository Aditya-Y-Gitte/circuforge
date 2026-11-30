using System.Net;
using System.Net.Http.Json;
using backend.Data;
using backend.DTOs.Marketplace;
using backend.Modules.Registration.Contracts;
using backend.Models.Industries;
using backend.Models.Marketplace;
using backend.Models.Registration;
using backend.Models.Waste;
using backend.Modules.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Circuforge.Backend.Tests;

public sealed class RegistrationConcurrencyTests
    : IClassFixture<CircuforgeApplicationFactory>
{
    private readonly CircuforgeApplicationFactory _factory;

    public RegistrationConcurrencyTests(CircuforgeApplicationFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task ParallelApprovalRequestsConvergeOnOneProvisionedOrganization()
    {
        var submission = await SubmitPaperApplicationAsync();
        await _factory.EnsureOrganizationAdminRoleAsync();
        var applicationId = await GetApplicationIdAsync(submission.ApplicationReference);

        var reviewResponse = await CreateGovernmentOfficerClient().PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/start-review",
            content: null);
        Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);

        var approvals = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ =>
                CreateGovernmentOfficerClient().PostAsync(
                    $"/api/v1/government/registration-applications/{applicationId}/approve",
                    content: null)));

        Assert.All(approvals, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var application = await db.RegistrationApplications.SingleAsync(item =>
            item.Id == applicationId);

        Assert.Equal(applicationId, application.ApprovedIndustryId);
        Assert.Equal(1, await db.Industries.CountAsync(item => item.Id == applicationId));
        Assert.Equal(1, await db.Plants.CountAsync(item => item.IndustryId == applicationId));
        Assert.Equal(1, await db.ContactPersons.CountAsync(item => item.IndustryId == applicationId));
        Assert.Equal(1, await db.AuditLogs.CountAsync(item =>
            item.EntityId == applicationId && item.Action == "ApproveAndProvision"));
    }

    [Fact]
    public async Task ParallelApproveAndRejectRequestsProduceOneDecisionAndOneConflict()
    {
        var submission = await SubmitPaperApplicationAsync();
        await _factory.EnsureOrganizationAdminRoleAsync();
        var applicationId = await GetApplicationIdAsync(submission.ApplicationReference);
        var reviewResponse = await CreateGovernmentOfficerClient().PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/start-review",
            content: null);
        Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);

        var decisions = await Task.WhenAll(
            CreateGovernmentOfficerClient().PostAsync(
                $"/api/v1/government/registration-applications/{applicationId}/approve",
                content: null),
            CreateGovernmentOfficerClient().PostAsJsonAsync(
                $"/api/v1/government/registration-applications/{applicationId}/reject",
                new RejectRegistrationApplicationDto
                {
                    ApplicantVisibleReason = "The competing review rejected the application."
                }));

        Assert.Equal(1, decisions.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, decisions.Count(response => response.StatusCode == HttpStatusCode.Conflict));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var application = await db.RegistrationApplications.SingleAsync(item =>
            item.Id == applicationId);
        Assert.Contains(
            application.Status,
            new[]
            {
                RegistrationApplicationStatuses.Approved,
                RegistrationApplicationStatuses.Rejected
            });
    }

    private HttpClient CreateGovernmentOfficerClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            AuthRoles.GovernmentOfficer);
        return client;
    }

    private async Task<backend.DTOs.Industry.IndustryRegistrationResponseDto>
        SubmitPaperApplicationAsync()
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations",
            RegistrationRequestData.Create(paperSectorId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return Assert.IsType<backend.DTOs.Industry.IndustryRegistrationResponseDto>(
            await response.Content.ReadFromJsonAsync<
                backend.DTOs.Industry.IndustryRegistrationResponseDto>());
    }

    private async Task<Guid> GetApplicationIdAsync(string applicationReference)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.RegistrationApplications
            .Where(item => item.ApplicationReference == applicationReference)
            .Select(item => item.Id)
            .SingleAsync();
    }
}

public sealed class FacilityGatingTests
    : IClassFixture<CircuforgeApplicationFactory>
{
    private readonly CircuforgeApplicationFactory _factory;

    public FacilityGatingTests(CircuforgeApplicationFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task ListingCannotPublishUntilGovernmentVerifiesItsFacility()
    {
        var industryId = Guid.NewGuid();
        var plantId = Guid.NewGuid();
        var listingId = Guid.NewGuid();
        await SeedDraftListingAsync(industryId, plantId, listingId);

        var industryAdmin = CreateOrganizationAdministratorClient(industryId);
        var publishRequest = new ChangeMarketplaceListingStatusDto { Status = "Published" };
        var denied = await industryAdmin.PatchAsJsonAsync(
            $"/api/waste/listings/{listingId}/status",
            publishRequest);

        Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode);

        var governmentOfficer = CreateGovernmentOfficerClient();
        var verification = await governmentOfficer.PostAsJsonAsync(
            $"/api/v1/government/facilities/{plantId}/verify",
            new FacilityVerificationDto { Notes = "Verified during readiness test." });
        var published = await industryAdmin.PatchAsJsonAsync(
            $"/api/waste/listings/{listingId}/status",
            publishRequest);

        Assert.Equal(HttpStatusCode.OK, verification.StatusCode);
        Assert.Equal(HttpStatusCode.OK, published.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var listing = await db.MarketplaceListings.SingleAsync(item => item.Id == listingId);
        var plant = await db.Plants.SingleAsync(item => item.Id == plantId);

        Assert.True(plant.IsVerified);
        Assert.True(listing.IsPublished);
        Assert.Equal("Published", listing.Status);
    }

    [Theory]
    [InlineData("PendingApproval")]
    [InlineData("Suspended")]
    public async Task PendingOrSuspendedOrganizationCannotPublishListing(
        string industryStatus)
    {
        var industryId = Guid.NewGuid();
        var plantId = Guid.NewGuid();
        var listingId = Guid.NewGuid();
        await SeedDraftListingAsync(
            industryId,
            plantId,
            listingId,
            industryStatus);

        var industryAdmin = CreateOrganizationAdministratorClient(industryId);
        var response = await industryAdmin.PatchAsJsonAsync(
            $"/api/waste/listings/{listingId}/status",
            new ChangeMarketplaceListingStatusDto { Status = "Published" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var listing = await db.MarketplaceListings
            .SingleAsync(item => item.Id == listingId);
        Assert.False(listing.IsPublished);
        Assert.Equal("Draft", listing.Status);
    }

    private HttpClient CreateOrganizationAdministratorClient(Guid industryId)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            AuthRoles.OrganizationAdmin);
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.OrganizationHeader,
            industryId.ToString());
        return client;
    }

    private HttpClient CreateGovernmentOfficerClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            AuthRoles.GovernmentOfficer);
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            Guid.NewGuid().ToString());
        return client;
    }

    private async Task SeedDraftListingAsync(
        Guid industryId,
        Guid plantId,
        Guid listingId,
        string industryStatus = "Active")
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var now = DateTime.UtcNow;
        var inventoryId = Guid.NewGuid();

        db.Industries.Add(new Industry
        {
            Id = industryId,
            CompanyName = "Facility Gate Test Organization",
            RegistrationId = $"IND-{industryId:N}",
            Status = industryStatus,
            CreatedAt = now
        });
        db.Plants.Add(new Plant
        {
            Id = plantId,
            IndustryId = industryId,
            Name = "Unverified Test Facility",
            PlantCode = $"PLT-{plantId:N}",
            PlantType = "Manufacturing",
            Address = "Test address",
            AnnualCapacity = 100,
            Status = "Active",
            IsVerified = false,
            CreatedAt = now
        });
        db.WasteInventories.Add(new WasteInventory
        {
            Id = inventoryId,
            PlantId = plantId,
            WasteTypeId = Guid.NewGuid(),
            UnitId = Guid.NewGuid(),
            Quantity = 100,
            AvailableQuantity = 100,
            PricePerUnit = 1,
            AvailableFrom = DateOnly.FromDateTime(now),
            Classification = "Non-Hazardous",
            InventoryCode = $"INV-{inventoryId:N}",
            Status = "Available",
            CreatedAt = now
        });
        db.MarketplaceListings.Add(new MarketplaceListing
        {
            Id = listingId,
            WasteInventoryId = inventoryId,
            ListingCode = $"LST-{listingId:N}",
            Title = "Facility gate test listing",
            Description = "A draft listing used to validate facility gating.",
            AvailableQuantity = 100,
            PricePerUnit = 1,
            MinimumOrderQuantity = 1,
            PublishDate = DateOnly.FromDateTime(now),
            ExpiryDate = DateOnly.FromDateTime(now.AddDays(30)),
            Status = "Draft",
            IsPublished = false,
            CreatedAt = now
        });
        await db.SaveChangesAsync();
    }
}
