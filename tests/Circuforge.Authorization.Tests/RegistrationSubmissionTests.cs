using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using backend.Data;
using backend.DTOs.Industry;
using backend.Models.Registration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class RegistrationSubmissionTests
    : IClassFixture<CircuforgeApplicationFactory>
{
    private readonly CircuforgeApplicationFactory _factory;

    public RegistrationSubmissionTests(CircuforgeApplicationFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task SubmissionCreatesApplicationAndReturnsOneTimeTrackingSecret()
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations",
            RegistrationRequestData.Create(paperSectorId));

        var submission = await response.Content
            .ReadFromJsonAsync<IndustryRegistrationResponseDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(submission);
        Assert.True(submission!.Success);
        Assert.Equal(RegistrationApplicationStatuses.Submitted, submission.Status);
        Assert.StartsWith("REG-", submission.ApplicationReference);
        Assert.NotEmpty(submission.TrackingSecret);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var application = await db.RegistrationApplications.SingleAsync(item =>
            item.ApplicationReference == submission.ApplicationReference);

        Assert.Equal(
            Convert.ToHexString(SHA256.HashData(
                Encoding.UTF8.GetBytes(submission.TrackingSecret))),
            application.TrackingSecretHash);
        Assert.NotEqual(submission.TrackingSecret, application.TrackingSecretHash);
        Assert.False(await db.Industries.AnyAsync());
        Assert.False(await db.Plants.AnyAsync());
        Assert.False(await db.ContactPersons.AnyAsync());
    }

    [Fact]
    public async Task TrackingRequiresSecretAndReturnsOnlyLimitedStatus()
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var client = _factory.CreateClient();
        var submissionResponse = await client.PostAsJsonAsync(
            "/api/registrations",
            RegistrationRequestData.Create(paperSectorId));
        var submission = await submissionResponse.Content
            .ReadFromJsonAsync<IndustryRegistrationResponseDto>();

        Assert.Equal(HttpStatusCode.Created, submissionResponse.StatusCode);
        Assert.NotNull(submission);

        var trackedResponse = await client.PostAsJsonAsync(
            "/api/registrations/tracking",
            new RegistrationTrackingRequestDto
            {
                ApplicationReference = submission!.ApplicationReference,
                TrackingSecret = submission.TrackingSecret
            });
        var tracked = await trackedResponse.Content
            .ReadFromJsonAsync<RegistrationTrackingResponseDto>();

        Assert.Equal(HttpStatusCode.OK, trackedResponse.StatusCode);
        Assert.NotNull(tracked);
        Assert.Equal(submission.ApplicationReference, tracked!.ApplicationReference);
        Assert.Equal(RegistrationApplicationStatuses.Submitted, tracked.Status);

        var invalidResponse = await client.PostAsJsonAsync(
            "/api/registrations/tracking",
            new RegistrationTrackingRequestDto
            {
                ApplicationReference = submission.ApplicationReference,
                TrackingSecret = "invalid-secret"
            });

        Assert.Equal(HttpStatusCode.NotFound, invalidResponse.StatusCode);
        Assert.Contains(
            "The application could not be found.",
            await invalidResponse.Content.ReadAsStringAsync());
    }

    public static TheoryData<string> OpenApplicationIdentityCases => new()
    {
        "GSTIN",
        "CIN",
        "PlantCode"
    };

    [Theory]
    [MemberData(nameof(OpenApplicationIdentityCases))]
    public async Task SubmissionRejectsIdentityAlreadyUsedByOpenApplication(
        string identityField)
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var original = RegistrationRequestData.Create(paperSectorId);
        var duplicate = RegistrationRequestData.Create(paperSectorId);
        ApplyDuplicateIdentity(identityField, original, duplicate);

        var first = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations",
            original);
        var second = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations",
            duplicate);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    private static void ApplyDuplicateIdentity(
        string identityField,
        RegisterIndustryRequestDTO source,
        RegisterIndustryRequestDTO target)
    {
        switch (identityField)
        {
            case "GSTIN":
                target.GSTIN = source.GSTIN;
                break;
            case "CIN":
                target.CIN = source.CIN;
                break;
            case "PlantCode":
                target.PlantCode = source.PlantCode;
                break;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(identityField),
                    identityField,
                    "Unknown registration identity field.");
        }
    }
}

internal static class RegistrationRequestData
{
    public static RegisterIndustryRequestDTO Create(Guid sectorId) => new()
    {
        CompanyName = $"Registration {Guid.NewGuid():N}",
        GSTIN = $"GSTIN-{Guid.NewGuid():N}",
        CIN = $"CIN-{Guid.NewGuid():N}",
        Email = $"{Guid.NewGuid():N}@example.test",
        Phone = "1000000000",
        RegisteredAddress = "Registration address",
        SectorId = sectorId,
        FoundedYear = 2020,
        EmployeeCount = 25,
        PlantName = "Primary Plant",
        PlantCode = $"PLANT-{Guid.NewGuid():N}",
        PlantType = "Manufacturing",
        PlantAddress = "Plant address",
        AnnualCapacity = 100,
        PlantEmployeeCount = 10,
        ContactName = "Registration Contact",
        ContactEmail = $"contact-{Guid.NewGuid():N}@example.test",
        ContactPhone = "1000000001",
        Designation = "Manager"
    };
}
