using System.Net;
using System.Net.Http.Json;
using backend.Data;
using backend.DTOs.Auth;
using backend.DTOs.Common;
using backend.DTOs.Industry;
using backend.Modules.Registration.Contracts;
using backend.Models.Identity;
using backend.Modules.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class RegistrationActivationTests
    : IClassFixture<CircuforgeApplicationFactory>
{
    private const string ActivationPassword = "Activation@12345";
    private readonly CircuforgeApplicationFactory _factory;

    public RegistrationActivationTests(CircuforgeApplicationFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task ApprovedApplicantCanActivateOnceAndSignInAsOrganizationAdministrator()
    {
        var submission = await SubmitAndApproveApplicationAsync();
        await EnsureOrganizationAdminRoleAsync();
        var request = ActivationRequestData.Create(submission, ActivationPassword);

        var activation = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations/activate",
            request);
        var activated = await activation.Content.ReadFromJsonAsync<OperationResultDto>();
        var retry = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations/activate",
            request);

        Assert.Equal(HttpStatusCode.OK, activation.StatusCode);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.NotNull(activated);
        Assert.True(activated!.Success);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var application = await db.RegistrationApplications.SingleAsync(item =>
            item.ApplicationReference == submission.ApplicationReference);
        var user = await db.Users.SingleAsync(item =>
            item.Email == application.PrimaryContactEmail.ToLower());
        var role = await db.Roles.SingleAsync(item => item.Name == AuthRoles.OrganizationAdmin);
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        Assert.Equal(application.ApprovedIndustryId, user.IndustryId);
        Assert.True(user.IsActive);
        Assert.False(user.EmailVerified);
        Assert.NotEqual(ActivationPassword, user.PasswordHash);
        Assert.NotEqual(
            PasswordVerificationResult.Failed,
            hasher.VerifyHashedPassword(user, user.PasswordHash, ActivationPassword));
        Assert.Equal(1, await db.UserRoles.CountAsync(item =>
            item.UserId == user.Id && item.RoleId == role.Id && !item.IsDeleted));
        Assert.Equal(1, await db.AuditLogs.CountAsync(item =>
            item.EntityId == application.Id &&
            item.Action == "ActivateOrganizationAdministrator"));

        var login = await _factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequestDto
            {
                Email = user.Email,
                Password = ActivationPassword,
                Role = AuthRoles.OrganizationAdmin
            });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task UnapprovedApplicationCannotActivateAnAccount()
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var submissionResponse = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations",
            RegistrationRequestData.Create(paperSectorId));
        var submission = await submissionResponse.Content
            .ReadFromJsonAsync<IndustryRegistrationResponseDto>();
        var validSubmission = Assert.IsType<IndustryRegistrationResponseDto>(submission);

        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations/activate",
            ActivationRequestData.Create(validSubmission, ActivationPassword));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var application = await db.RegistrationApplications.SingleAsync(item =>
            item.ApplicationReference == validSubmission.ApplicationReference);
        Assert.False(await db.Users.AnyAsync(user =>
            user.Email == application.PrimaryContactEmail.ToLower()));
    }

    [Fact]
    public async Task ActivationReplayDoesNotRestoreRemovedOrganizationAdministratorRole()
    {
        var submission = await SubmitAndApproveApplicationAsync();
        await EnsureOrganizationAdminRoleAsync();
        var request = ActivationRequestData.Create(submission, ActivationPassword);

        var activation = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations/activate",
            request);
        Assert.Equal(HttpStatusCode.OK, activation.StatusCode);

        Guid userId;
        Guid roleId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var application = await db.RegistrationApplications.SingleAsync(item =>
                item.ApplicationReference == submission.ApplicationReference);
            userId = await db.Users
                .Where(item => item.Email == application.PrimaryContactEmail.ToLower())
                .Select(item => item.Id)
                .SingleAsync();
            roleId = await db.Roles
                .Where(item => item.Name == AuthRoles.OrganizationAdmin)
                .Select(item => item.Id)
                .SingleAsync();
            var assignment = await db.UserRoles.SingleAsync(item =>
                item.UserId == userId && item.RoleId == roleId);
            assignment.IsDeleted = true;
            assignment.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        var replay = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations/activate",
            request);

        Assert.Equal(HttpStatusCode.Conflict, replay.StatusCode);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var persistedAssignment = await verificationDb.UserRoles.SingleAsync(item =>
            item.UserId == userId && item.RoleId == roleId);
        Assert.True(persistedAssignment.IsDeleted);
    }

    [Fact]
    public async Task ConcurrentRefreshRequestsProduceOneSuccessfulRotation()
    {
        var submission = await SubmitAndApproveApplicationAsync();
        await EnsureOrganizationAdminRoleAsync();
        var activation = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations/activate",
            ActivationRequestData.Create(submission, ActivationPassword));
        Assert.Equal(HttpStatusCode.OK, activation.StatusCode);

        string email;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var application = await db.RegistrationApplications.SingleAsync(item =>
                item.ApplicationReference == submission.ApplicationReference);
            email = application.PrimaryContactEmail;
        }

        var login = await _factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequestDto
            {
                Email = email,
                Password = ActivationPassword,
                Role = AuthRoles.OrganizationAdmin
            });
        var session = await login.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.NotNull(session);

        var refreshes = await Task.WhenAll(
            Enumerable.Range(0, 2).Select(_ =>
                _factory.CreateClient().PostAsJsonAsync(
                    "/api/auth/refresh",
                    new RefreshTokenDto { RefreshToken = session!.RefreshToken })));

        Assert.Equal(1, refreshes.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, refreshes.Count(response =>
            response.StatusCode == HttpStatusCode.Unauthorized));
    }

    private async Task<IndustryRegistrationResponseDto> SubmitAndApproveApplicationAsync()
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var client = _factory.CreateClient();
        var submissionResponse = await client.PostAsJsonAsync(
            "/api/registrations",
            RegistrationRequestData.Create(paperSectorId));
        var submission = await submissionResponse.Content
            .ReadFromJsonAsync<IndustryRegistrationResponseDto>();
        var approvedSubmission = Assert.IsType<IndustryRegistrationResponseDto>(submission);
        var applicationId = await GetApplicationIdAsync(approvedSubmission.ApplicationReference);
        var officer = _factory.CreateClient();
        officer.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            AuthRoles.GovernmentOfficer);

        var startReview = await officer.PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/start-review",
            content: null);
        var approval = await officer.PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/approve",
            content: null);

        Assert.Equal(HttpStatusCode.Created, submissionResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, startReview.StatusCode);
        Assert.Equal(HttpStatusCode.OK, approval.StatusCode);
        return approvedSubmission;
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

    private async Task EnsureOrganizationAdminRoleAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (await db.Roles.AnyAsync(role => role.Name == AuthRoles.OrganizationAdmin))
        {
            return;
        }

        db.Roles.Add(new Role
        {
            Id = Guid.NewGuid(),
            Name = AuthRoles.OrganizationAdmin,
            DisplayName = "Organization Administrator",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }
}

internal static class ActivationRequestData
{
    public static ActivateRegistrationApplicationDto Create(
        IndustryRegistrationResponseDto submission,
        string password) => new()
    {
        ApplicationReference = submission.ApplicationReference,
        TrackingSecret = submission.TrackingSecret,
        Password = password,
        ConfirmPassword = password
    };
}
