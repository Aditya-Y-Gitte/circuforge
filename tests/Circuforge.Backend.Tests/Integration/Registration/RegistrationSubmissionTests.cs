using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using backend.Data;
using backend.DTOs.Industry;
using backend.DTOs.Masters.Sectors;
using backend.Models.Identity;
using backend.Models.Registration;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Circuforge.Backend.Tests;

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
            "/api/v1/registrations",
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
        Assert.False(string.IsNullOrWhiteSpace(application.ApplicantPasswordHash));
        Assert.NotEqual(RegistrationRequestData.Password, application.ApplicantPasswordHash);
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var applicant = new User
        {
            Id = Guid.NewGuid(),
            Email = application.PrimaryContactEmail
        };
        Assert.NotEqual(
            PasswordVerificationResult.Failed,
            hasher.VerifyHashedPassword(
                applicant,
                application.ApplicantPasswordHash!,
                RegistrationRequestData.Password));
        Assert.False(await db.Users.AnyAsync());
        Assert.False(await db.Industries.AnyAsync());
        Assert.False(await db.Plants.AnyAsync());
        Assert.False(await db.ContactPersons.AnyAsync());
    }

    [Fact]
    public async Task PublicSectorLookupReturnsOnlyPhaseOneRegistrationSectors()
    {
        await _factory.GetOrCreateSectorAsync("Paper");
        await _factory.GetOrCreateSectorAsync("Sugar");
        await _factory.GetOrCreateSectorAsync("Steel");

        var response = await _factory.CreateClient().GetAsync(
            "/api/v1/registrations/sectors");
        var sectors = await response.Content.ReadFromJsonAsync<List<SectorDto>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(sectors);
        Assert.Equal(
            new[] { "Paper", "Sugar" },
            sectors!.Select(sector => sector.Name).OrderBy(name => name).ToArray());
    }

    [Fact]
    public async Task TrackingRequiresSecretAndReturnsOnlyApplicantSafeDetails()
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var client = _factory.CreateClient();
        var submissionResponse = await client.PostAsJsonAsync(
            "/api/v1/registrations",
            RegistrationRequestData.Create(paperSectorId));
        var submission = await submissionResponse.Content
            .ReadFromJsonAsync<IndustryRegistrationResponseDto>();

        Assert.Equal(HttpStatusCode.Created, submissionResponse.StatusCode);
        Assert.NotNull(submission);

        var trackedResponse = await client.PostAsJsonAsync(
            "/api/v1/registrations/tracking",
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
            "/api/v1/registrations/tracking",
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
            "/api/v1/registrations",
            original);
        var second = await _factory.CreateClient().PostAsJsonAsync(
            "/api/v1/registrations",
            duplicate);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    public static TheoryData<string> TerminalApplicationStatuses => new()
    {
        RegistrationApplicationStatuses.Rejected,
        RegistrationApplicationStatuses.Withdrawn
    };

    [Theory]
    [MemberData(nameof(TerminalApplicationStatuses))]
    public async Task TerminalApplicationIdentityCanBeResubmitted(string terminalStatus)
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var request = RegistrationRequestData.Create(paperSectorId);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.RegistrationApplications.Add(new RegistrationApplication
            {
                Id = Guid.NewGuid(),
                ApplicationReference = $"REG-{Guid.NewGuid():N}".ToUpperInvariant(),
                TrackingSecretHash = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
                Status = terminalStatus,
                CompanyName = request.CompanyName,
                GSTIN = request.GSTIN,
                CIN = request.CIN,
                Email = request.Email,
                Phone = request.Phone,
                RegisteredAddress = request.RegisteredAddress,
                SectorId = request.SectorId,
                PrimaryPlantName = request.PlantName,
                PrimaryPlantCode = request.PlantCode,
                PrimaryPlantType = request.PlantType,
                PrimaryPlantAddress = request.PlantAddress,
                PrimaryContactName = request.ContactName,
                PrimaryContactDesignation = request.Designation,
                PrimaryContactEmail = request.ContactEmail,
                PrimaryContactPhone = request.ContactPhone,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/v1/registrations",
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    public static TheoryData<string> InvalidRegistrationInputs => new()
    {
        "GSTIN",
        "CIN",
        "CompanyEmail",
        "CompanyPhone",
        "Website",
        "CompanyNameLength",
        "RegisteredAddressLength",
        "PlantCode",
        "PlantNameLength",
        "ContactEmail",
        "ContactPhone",
        "DesignationLength",
        "PasswordMismatch",
        "PasswordPolicy"
    };

    [Theory]
    [MemberData(nameof(InvalidRegistrationInputs))]
    public async Task SubmissionRejectsMalformedOrOversizedInput(string invalidField)
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var request = RegistrationRequestData.Create(paperSectorId);
        ApplyInvalidInput(invalidField, request);

        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/v1/registrations",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SubmissionNormalizesIdentityAndPhoneFields()
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var request = RegistrationRequestData.Create(paperSectorId);
        request.GSTIN = request.GSTIN.ToLowerInvariant();
        request.CIN = request.CIN.ToLowerInvariant();
        request.Phone = "+91 (98765) 43210";
        request.ContactPhone = "+91-98765-43210";

        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/v1/registrations",
            request);
        var submission = await response.Content
            .ReadFromJsonAsync<IndustryRegistrationResponseDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var application = await db.RegistrationApplications.SingleAsync(item =>
            item.ApplicationReference == submission!.ApplicationReference);
        Assert.Equal(request.GSTIN.ToUpperInvariant(), application.GSTIN);
        Assert.Equal(request.CIN.ToUpperInvariant(), application.CIN);
        Assert.Equal("+919876543210", application.Phone);
        Assert.Equal("+919876543210", application.PrimaryContactPhone);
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

    private static void ApplyInvalidInput(
        string invalidField,
        RegisterIndustryRequestDTO request)
    {
        switch (invalidField)
        {
            case "GSTIN": request.GSTIN = "27INVALID"; break;
            case "CIN": request.CIN = "U123"; break;
            case "CompanyEmail": request.Email = "not-an-email"; break;
            case "CompanyPhone": request.Phone = "phone"; break;
            case "Website": request.Website = "ftp://example.test"; break;
            case "CompanyNameLength": request.CompanyName = new string('C', 201); break;
            case "RegisteredAddressLength":
                request.RegisteredAddress = new string('A', 1001);
                break;
            case "PlantCode": request.PlantCode = "invalid plant code!"; break;
            case "PlantNameLength": request.PlantName = new string('P', 201); break;
            case "ContactEmail": request.ContactEmail = "not-an-email"; break;
            case "ContactPhone": request.ContactPhone = "phone"; break;
            case "DesignationLength": request.Designation = new string('D', 151); break;
            case "PasswordMismatch": request.ConfirmPassword = "DifferentPassword@123"; break;
            case "PasswordPolicy":
                request.Password = "weak";
                request.ConfirmPassword = "weak";
                break;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(invalidField),
                    invalidField,
                    "Unknown invalid registration field.");
        }
    }
}

internal static class RegistrationRequestData
{
    public const string Password = "Registration@12345";

    public static RegisterIndustryRequestDTO Create(Guid sectorId) => new()
    {
        CompanyName = $"Registration {Guid.NewGuid():N}",
        GSTIN = TestRegistrationIdentityData.CreateGstin(),
        CIN = TestRegistrationIdentityData.CreateCin(),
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
        Designation = "Manager",
        Password = Password,
        ConfirmPassword = Password
    };
}
