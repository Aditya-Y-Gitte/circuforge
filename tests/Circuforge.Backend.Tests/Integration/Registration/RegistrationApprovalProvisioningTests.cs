using System.Net;
using System.Net.Http.Json;
using backend.Data;
using backend.DTOs.Industry;
using backend.Modules.Registration.Contracts;
using backend.Models.Industries;
using backend.Models.Registration;
using backend.Modules.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Circuforge.Backend.Tests;

public sealed class RegistrationApprovalProvisioningTests
    : IClassFixture<CircuforgeApplicationFactory>
{
    private readonly CircuforgeApplicationFactory _factory;

    public RegistrationApprovalProvisioningTests(CircuforgeApplicationFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task GovernmentCanVerifyFacilityWithoutChangingOperationalStatus()
    {
        var sectorId = await _factory.GetOrCreateSectorAsync(
            $"Facility-Verification-{Guid.NewGuid():N}");
        Guid plantId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var industry = new Industry
            {
                Id = Guid.NewGuid(),
                CompanyName = "Facility Verification Test Industry",
                RegistrationId = $"IND-{Guid.NewGuid():N}",
                SectorId = sectorId,
                Status = "Active",
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };
            var plant = new Plant
            {
                Id = Guid.NewGuid(),
                IndustryId = industry.Id,
                Name = "Verification Test Plant",
                PlantCode = $"PLT-{Guid.NewGuid():N}",
                PlantType = "Manufacturing Plant",
                Address = "Test Address",
                AnnualCapacity = 100,
                Status = "Active",
                IsVerified = false,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };
            db.Industries.Add(industry);
            db.Plants.Add(plant);
            await db.SaveChangesAsync();
            plantId = plant.Id;
        }

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            AuthRoles.GovernmentOfficer);
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            Guid.NewGuid().ToString());

        var verifyResponse = await client.PostAsJsonAsync(
            $"/api/v1/government/facilities/{plantId}/verify",
            new FacilityVerificationDto { Notes = "Site inspection completed." });

        Assert.Equal(HttpStatusCode.OK, verifyResponse.StatusCode);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var plant = await db.Plants.SingleAsync(item => item.Id == plantId);
            Assert.True(plant.IsVerified);
            Assert.Equal("Active", plant.Status);
            Assert.Equal("Site inspection completed.", plant.VerificationNotes);
            Assert.NotNull(plant.VerifiedAt);
        }
    }

    [Theory]
    [InlineData("PendingApproval")]
    [InlineData("Suspended")]
    public async Task GovernmentCannotVerifyFacilityForNonActiveIndustry(
        string industryStatus)
    {
        var sectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var industryId = Guid.NewGuid();
        var plantId = Guid.NewGuid();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Industries.Add(new Industry
            {
                Id = industryId,
                CompanyName = "Facility Eligibility Industry",
                RegistrationId = $"IND-{Guid.NewGuid():N}",
                GSTIN = $"GSTIN-{Guid.NewGuid():N}",
                CIN = $"CIN-{Guid.NewGuid():N}",
                Email = "facility-eligibility@example.test",
                Phone = "1000000001",
                RegisteredAddress = "Registered address",
                FoundedYear = 2020,
                EmployeeCount = 10,
                SectorId = sectorId,
                Status = industryStatus,
                CreatedAt = DateTime.UtcNow
            });
            db.Plants.Add(new Plant
            {
                Id = plantId,
                IndustryId = industryId,
                Name = "Ineligible Facility",
                PlantCode = $"PLT-{Guid.NewGuid():N}",
                PlantType = "Manufacturing",
                Address = "Facility address",
                AnnualCapacity = 100,
                EmployeeCount = 10,
                Status = "Active",
                IsVerified = false,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var government = _factory.CreateClient();
        government.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            AuthRoles.GovernmentOfficer);
        government.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            Guid.NewGuid().ToString());
        var response = await government.PostAsJsonAsync(
            $"/api/v1/government/facilities/{plantId}/verify",
            new FacilityVerificationDto());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        Assert.False((await verificationDb.Plants.SingleAsync(item =>
            item.Id == plantId)).IsVerified);
    }

    [Fact]
    public async Task ApprovalProvisionsTheApplicationExactlyOnceAndRecordsItsAuditTrail()
    {
        var submission = await SubmitPaperApplicationAsync();
        await _factory.EnsureOrganizationAdminRoleAsync();
        var applicationId = await GetApplicationIdAsync(submission.ApplicationReference);
        var officer = CreateGovernmentOfficerClient();

        var review = await officer.PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/start-review",
            content: null);
        var approval = await officer.PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/approve",
            content: null);
        var provisioned = await approval.Content
            .ReadFromJsonAsync<RegistrationApplicationApprovalDto>();
        var retry = await officer.PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/approve",
            content: null);
        var retriedProvisioning = await retry.Content
            .ReadFromJsonAsync<RegistrationApplicationApprovalDto>();

        Assert.Equal(HttpStatusCode.OK, review.StatusCode);
        Assert.Equal(HttpStatusCode.OK, approval.StatusCode);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.NotNull(provisioned);
        Assert.NotNull(retriedProvisioning);
        Assert.Equal(provisioned!.IndustryId, retriedProvisioning!.IndustryId);
        Assert.Equal(provisioned.PlantId, retriedProvisioning.PlantId);
        Assert.Equal(provisioned.ContactPersonId, retriedProvisioning.ContactPersonId);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var application = await db.RegistrationApplications.SingleAsync(item => item.Id == applicationId);
        var industry = await db.Industries.SingleAsync(item => item.Id == provisioned.IndustryId);
        var plant = await db.Plants.SingleAsync(item => item.Id == provisioned.PlantId);
        var contact = await db.ContactPersons.SingleAsync(item => item.Id == provisioned.ContactPersonId);
        var history = await db.RegistrationApplicationStatusHistory
            .Where(item => item.RegistrationApplicationId == applicationId)
            .OrderBy(item => item.CreatedAt)
            .ToListAsync();
        var audit = await db.AuditLogs.SingleAsync(item =>
            item.EntityId == applicationId && item.Action == "ApproveAndProvision");

        Assert.Equal(RegistrationApplicationStatuses.Approved, application.Status);
        Assert.Equal(industry.Id, application.ApprovedIndustryId);
        Assert.Equal(application.CompanyName, industry.CompanyName);
        Assert.Equal(application.SectorId, industry.SectorId);
        Assert.True(plant.IsPrimary);
        Assert.Equal(industry.Id, plant.IndustryId);
        Assert.Equal(application.PrimaryPlantCode, plant.PlantCode);
        Assert.False(plant.IsVerified);
        Assert.Equal("Active", plant.Status);
        Assert.True(contact.IsPrimary);
        Assert.Equal(industry.Id, contact.IndustryId);
        Assert.Equal(application.PrimaryContactEmail, contact.Email);
        Assert.Equal(RegistrationApplicationStatuses.Approved, history[^1].NewStatus);
        Assert.Contains(industry.Id.ToString(), audit.NewValuesJson);
        Assert.Equal(1, await db.Industries.CountAsync(item => item.Id == industry.Id));
        Assert.Equal(1, await db.Plants.CountAsync(item => item.IndustryId == industry.Id));
        Assert.Equal(1, await db.ContactPersons.CountAsync(item => item.IndustryId == industry.Id));
        var applicant = await db.Users.SingleAsync(item =>
            item.IndustryId == industry.Id &&
            item.Email == application.PrimaryContactEmail.ToLower());
        Assert.False(string.IsNullOrWhiteSpace(applicant.PasswordHash));
        Assert.Null(application.ApplicantPasswordHash);
    }

    [Fact]
    public async Task ApprovalRequiresAnApplicationAlreadyUnderReview()
    {
        var submission = await SubmitPaperApplicationAsync();
        var applicationId = await GetApplicationIdAsync(submission.ApplicationReference);

        var response = await CreateGovernmentOfficerClient().PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/approve",
            content: null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.False(await db.Industries.AnyAsync(item => item.Id == applicationId));
    }

    public static TheoryData<string> OperationalIdentityCases => new()
    {
        "GSTIN",
        "CIN",
        "PlantCode"
    };

    [Theory]
    [MemberData(nameof(OperationalIdentityCases))]
    public async Task ApprovalRechecksOperationalIdentityBeforeProvisioning(
        string identityField)
    {
        var submission = await SubmitPaperApplicationAsync();
        await _factory.EnsureOrganizationAdminRoleAsync();
        var applicationId = await GetApplicationIdAsync(submission.ApplicationReference);
        await SeedOperationalIdentityCollisionAsync(applicationId, identityField);
        var officer = CreateGovernmentOfficerClient();
        var review = await officer.PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/start-review",
            content: null);

        var approval = await officer.PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/approve",
            content: null);

        Assert.Equal(HttpStatusCode.OK, review.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, approval.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var application = await db.RegistrationApplications.SingleAsync(item =>
            item.Id == applicationId);
        Assert.Equal(RegistrationApplicationStatuses.UnderReview, application.Status);
        Assert.False(await db.Industries.AnyAsync(item => item.Id == applicationId));
    }

    [Fact]
    public async Task LegacyDirectApprovalRouteIsGone()
    {
        var response = await CreateGovernmentOfficerClient().PostAsync(
            $"/api/v1/admin/industries/{Guid.NewGuid()}/approve",
            content: null);

        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
    }

    private HttpClient CreateGovernmentOfficerClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            AuthRoles.GovernmentOfficer);
        return client;
    }

    private async Task<IndustryRegistrationResponseDto> SubmitPaperApplicationAsync()
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations",
            RegistrationRequestData.Create(paperSectorId));
        var submission = await response.Content
            .ReadFromJsonAsync<IndustryRegistrationResponseDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return Assert.IsType<IndustryRegistrationResponseDto>(submission);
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

    private async Task SeedOperationalIdentityCollisionAsync(
        Guid applicationId,
        string identityField)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var application = await db.RegistrationApplications.SingleAsync(item =>
            item.Id == applicationId);
        var industryId = Guid.NewGuid();
        db.Industries.Add(new Industry
        {
            Id = industryId,
            CompanyName = "Existing Operational Identity",
            RegistrationId = $"IND-{industryId:N}",
            GSTIN = identityField == "GSTIN"
                ? application.GSTIN
                : $"GSTIN-{Guid.NewGuid():N}",
            CIN = identityField == "CIN"
                ? application.CIN
                : $"CIN-{Guid.NewGuid():N}",
            Email = $"existing-{Guid.NewGuid():N}@example.test",
            Phone = "1000000002",
            RegisteredAddress = "Existing operational address",
            SectorId = application.SectorId,
            Status = "Active",
            CreatedAt = DateTime.UtcNow
        });

        if (identityField == "PlantCode")
        {
            db.Plants.Add(new Plant
            {
                Id = Guid.NewGuid(),
                IndustryId = industryId,
                Name = "Existing Operational Plant",
                PlantCode = application.PrimaryPlantCode,
                PlantType = "Manufacturing",
                Address = "Existing plant address",
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
    }
}
