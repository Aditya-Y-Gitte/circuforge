using System.Net;
using System.Net.Http.Json;
using backend.Data;
using backend.DTOs.Industry;
using backend.DTOs.Notifications;
using backend.DTOs.Registration;
using backend.Models.Identity;
using backend.Services.Registration;
using backend.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class RegistrationGovernmentNotificationTests
    : IClassFixture<CircuforgeApplicationFactory>
{
    private readonly CircuforgeApplicationFactory _factory;

    public RegistrationGovernmentNotificationTests(CircuforgeApplicationFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task SubmissionAndReviewCreateRegistrationNotificationsForGovernmentInbox()
    {
        var recipientId = await CreateGovernmentRecipientAsync();
        var submission = await SubmitPaperApplicationAsync();
        var applicationId = await GetApplicationIdAsync(submission.ApplicationReference);
        var officer = CreateGovernmentClient(recipientId);

        var submissionInbox = await officer.GetFromJsonAsync<NotificationListResponseDto>(
            "/api/notifications");
        var review = await officer.PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/start-review",
            content: null);
        var reviewedInbox = await officer.GetFromJsonAsync<NotificationListResponseDto>(
            "/api/notifications");

        Assert.NotNull(submissionInbox);
        Assert.Single(submissionInbox!.Items);
        Assert.Equal("New registration application submitted", submissionInbox.Items[0].Title);
        Assert.Equal(HttpStatusCode.OK, review.StatusCode);
        Assert.NotNull(reviewedInbox);
        Assert.Equal(2, reviewedInbox!.Items.Count);
        Assert.Contains(reviewedInbox.Items, item =>
            item.Title == "Registration application review started");
        Assert.Equal(2, reviewedInbox.UnreadCount);
    }

    [Fact]
    public async Task PublisherSupportsFutureResubmissionAndFacilityVerificationEvents()
    {
        var recipientId = await CreateGovernmentRecipientAsync();
        var submission = await SubmitPaperApplicationAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IRegistrationGovernmentNotificationService>();
        var application = await db.RegistrationApplications.SingleAsync(item =>
            item.ApplicationReference == submission.ApplicationReference);
        var plantId = Guid.NewGuid();

        await publisher.QueueInformationResubmittedAsync(application);
        await publisher.QueueFacilityVerificationRequestedAsync(
            plantId,
            application.CompanyName,
            "Primary Plant",
            initiatedByUserId: null);
        await db.SaveChangesAsync();

        var notifications = await db.Notifications
            .Where(item => item.UserId == recipientId && item.Category == "Registration")
            .ToListAsync();

        Assert.Contains(notifications, item =>
            item.Title == "Registration information resubmitted" &&
            item.ReferenceId == application.Id);
        Assert.Contains(notifications, item =>
            item.Title == "Facility verification requested" &&
            item.ReferenceId == plantId);
    }

    [Fact]
    public async Task InformationResubmissionCreatesRegistrationNotification()
    {
        var recipientId = await CreateGovernmentRecipientAsync();
        var submission = await SubmitPaperApplicationAsync();
        var applicationId = await GetApplicationIdAsync(submission.ApplicationReference);
        var officer = CreateGovernmentClient(recipientId);

        Assert.Equal(HttpStatusCode.OK, (
            await officer.PostAsync(
                $"/api/v1/government/registration-applications/{applicationId}/start-review",
                content: null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (
            await officer.PostAsJsonAsync(
                $"/api/v1/government/registration-applications/{applicationId}/information-requests",
                new RequestRegistrationInformationDto
                {
                    ApplicantVisibleMessage = "Please provide a current permit."
                })).StatusCode);

        Guid informationRequestId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            informationRequestId = await db.RegistrationInformationRequests
                .Where(item => item.RegistrationApplicationId == applicationId)
                .Select(item => item.Id)
                .SingleAsync();
        }

        var resubmission = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations/resubmit",
            new ResubmitRegistrationApplicationDto
            {
                ApplicationReference = submission.ApplicationReference,
                TrackingSecret = submission.TrackingSecret,
                Responses =
                [
                    new RegistrationInformationRequestResponseDto
                    {
                        InformationRequestId = informationRequestId,
                        ApplicantResponse = "The renewed permit has been uploaded."
                    }
                ]
            });

        Assert.Equal(HttpStatusCode.OK, resubmission.StatusCode);
        var inbox = await officer.GetFromJsonAsync<NotificationListResponseDto>(
            "/api/notifications");
        Assert.NotNull(inbox);
        Assert.Contains(inbox!.Items, item =>
            item.Title == "Registration information resubmitted");
    }

    private HttpClient CreateGovernmentClient(Guid userId)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            AuthRoles.GovernmentOfficer);
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            userId.ToString());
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

    private async Task<Guid> CreateGovernmentRecipientAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var role = await db.Roles.SingleOrDefaultAsync(item =>
            item.Name == AuthRoles.GovernmentOfficer);
        if (role is null)
        {
            role = new Role
            {
                Id = Guid.NewGuid(),
                Name = AuthRoles.GovernmentOfficer,
                DisplayName = "Government Officer",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            db.Roles.Add(role);
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Notification",
            LastName = "Officer",
            Email = $"government-notification-{Guid.NewGuid():N}@example.test",
            PasswordHash = "test-password-hash",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        db.UserRoles.Add(new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RoleId = role.Id,
            AssignedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return user.Id;
    }
}
