using System.Net;
using System.Net.Http.Json;
using backend.Data;
using backend.DTOs.Industry;
using backend.DTOs.Notifications;
using backend.DTOs.Plants;
using backend.Modules.Registration.Contracts;
using backend.DTOs.Government.Notifications;
using backend.Enums;
using backend.Models.Identity;
using backend.Models.Industries;
using backend.Models.Notifications;
using backend.Modules.Identity;
using backend.Modules.Registration.Services;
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
    public async Task GovernmentRouteListsMarksAndDeletesOnlyItsOwnNotifications()
    {
        var recipientId = await CreateGovernmentRecipientAsync();
        var otherRecipientId = await CreateGovernmentRecipientAsync();
        var now = DateTime.UtcNow;
        Guid ownedNotificationId;
        Guid otherNotificationId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            ownedNotificationId = Guid.NewGuid();
            otherNotificationId = Guid.NewGuid();
            db.Notifications.AddRange(
                new Notification
                {
                    Id = ownedNotificationId,
                    UserId = recipientId,
                    NotificationNumber = $"NOT-{Guid.NewGuid():N}",
                    Category = "Registration",
                    Title = "Owned registration notification",
                    Message = "This notification belongs to the government recipient.",
                    Severity = NotificationSeverity.Info,
                    Priority = "High",
                    IsRead = false,
                    IsArchived = false,
                    Channel = "InApp",
                    CreatedAt = now,
                    IsDeleted = false
                },
                new Notification
                {
                    Id = otherNotificationId,
                    UserId = otherRecipientId,
                    NotificationNumber = $"NOT-{Guid.NewGuid():N}",
                    Category = "Registration",
                    Title = "Other registration notification",
                    Message = "This notification belongs to another recipient.",
                    Severity = NotificationSeverity.Info,
                    Priority = "Normal",
                    IsRead = false,
                    IsArchived = false,
                    Channel = "InApp",
                    CreatedAt = now,
                    IsDeleted = false
                });
            await db.SaveChangesAsync();
        }

        var officer = CreateGovernmentClient(recipientId);
        var list = await officer.GetFromJsonAsync<NotificationCenterResponseDto>(
            "/api/government/notifications");

        Assert.NotNull(list);
        Assert.Contains(list!.Notifications, item => item.Id == ownedNotificationId);
        Assert.DoesNotContain(list.Notifications, item => item.Id == otherNotificationId);

        var markResponse = await officer.PutAsync(
            $"/api/government/notifications/{ownedNotificationId}/read",
            content: null);
        Assert.Equal(HttpStatusCode.OK, markResponse.StatusCode);

        var deleteResponse = await officer.DeleteAsync(
            $"/api/government/notifications/{ownedNotificationId}");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var owned = await verifyDb.Notifications
            .SingleAsync(item => item.Id == ownedNotificationId);
        var other = await verifyDb.Notifications
            .SingleAsync(item => item.Id == otherNotificationId);

        Assert.True(owned.IsRead);
        Assert.True(owned.IsDeleted);
        Assert.False(other.IsRead);
        Assert.False(other.IsDeleted);
    }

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

    [Fact]
    public async Task LaterPlantCreationQueuesOneVerificationEventPerGovernmentRecipient()
    {
        var firstRecipientId = await CreateGovernmentRecipientAsync();
        var secondRecipientId = await CreateGovernmentRecipientAsync();
        var industryId = await CreateIndustryWithPrimaryPlantAsync("Active");
        List<Guid> eligibleRecipientIds;
        using (var recipientScope = _factory.Services.CreateScope())
        {
            var recipientDb = recipientScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();
            eligibleRecipientIds = await recipientDb.Users
                .Where(user =>
                    !user.IsDeleted &&
                    user.IsActive &&
                    user.UserRoles.Any(assignment =>
                        !assignment.IsDeleted &&
                        assignment.Role.IsActive &&
                        (assignment.Role.Name == AuthRoles.GovernmentOfficer ||
                         assignment.Role.Name == AuthRoles.GovernmentSuperAdmin ||
                         assignment.Role.Name == AuthRoles.GovernmentUser ||
                         assignment.Role.Name == AuthRoles.SuperAdmin)))
                .Select(user => user.Id)
                .ToListAsync();
        }
        var industryAdmin = _factory.CreateClient();
        industryAdmin.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            AuthRoles.OrganizationAdmin);
        industryAdmin.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.OrganizationHeader,
            industryId.ToString());
        var response = await industryAdmin.PostAsJsonAsync(
            "/api/industry/plants",
            new CreatePlantDto
            {
                Name = "Secondary Recovery Plant",
                PlantCode = $"PLT-{Guid.NewGuid():N}",
                PlantType = "Recycling Facility",
                Address = "Secondary plant address",
                AnnualCapacity = 500,
                EmployeeCount = 20
            });

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());
        var plant = await response.Content.ReadFromJsonAsync<PlantDto>();

        Assert.NotNull(plant);
        Assert.False(plant!.IsVerified);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notifications = await db.Notifications
            .Where(item =>
                item.ReferenceId == plant.Id &&
                item.ReferenceType == "Plant" &&
                item.Title == "Facility verification requested")
            .ToListAsync();

        Assert.Equal(eligibleRecipientIds.Count, notifications.Count);
        Assert.All(eligibleRecipientIds, recipientId =>
            Assert.Single(notifications, item => item.UserId == recipientId));
        Assert.Single(notifications, item => item.UserId == firstRecipientId);
        Assert.Single(notifications, item => item.UserId == secondRecipientId);
    }

    [Theory]
    [InlineData("PendingApproval")]
    [InlineData("Suspended")]
    public async Task NonActiveIndustryCannotCreatePlantOrVerificationEvent(
        string industryStatus)
    {
        _ = await CreateGovernmentRecipientAsync();
        var industryId = await CreateIndustryWithPrimaryPlantAsync(industryStatus);
        var industryAdmin = _factory.CreateClient();
        industryAdmin.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            AuthRoles.OrganizationAdmin);
        industryAdmin.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.OrganizationHeader,
            industryId.ToString());
        int notificationCountBefore;
        using (var beforeScope = _factory.Services.CreateScope())
        {
            var beforeDb = beforeScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();
            notificationCountBefore = await beforeDb.Notifications.CountAsync(item =>
                item.ReferenceType == "Plant" &&
                item.Title == "Facility verification requested");
        }

        var response = await industryAdmin.PostAsJsonAsync(
            "/api/industry/plants",
            new CreatePlantDto
            {
                Name = "Ineligible Secondary Plant",
                PlantCode = $"PLT-{Guid.NewGuid():N}",
                PlantType = "Recycling Facility",
                Address = "Secondary plant address",
                AnnualCapacity = 500,
                EmployeeCount = 20
            });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(1, await db.Plants.CountAsync(item =>
            item.IndustryId == industryId));
        Assert.Equal(
            notificationCountBefore,
            await db.Notifications.CountAsync(item =>
                item.ReferenceType == "Plant" &&
                item.Title == "Facility verification requested"));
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

    private async Task<Guid> CreateIndustryWithPrimaryPlantAsync(string status)
    {
        var sectorId = await _factory.GetOrCreateSectorAsync("Paper");
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var industryId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        db.Industries.Add(new Industry
        {
            Id = industryId,
            CompanyName = "Notification Industry",
            RegistrationId = $"IND-{Guid.NewGuid():N}",
            GSTIN = $"27ABCDE{Random.Shared.Next(1000, 9999)}F1Z5",
            CIN = $"U12345MH2020PLC{Random.Shared.Next(100000, 999999)}",
            Email = "notification-industry@example.test",
            Phone = "+919876543210",
            RegisteredAddress = "Registered address",
            FoundedYear = 2020,
            EmployeeCount = 50,
            Status = status,
            SectorId = sectorId,
            CreatedAt = now
        });
        db.Plants.Add(new Plant
        {
            Id = Guid.NewGuid(),
            IndustryId = industryId,
            Name = "Primary Plant",
            PlantCode = $"PLT-{Guid.NewGuid():N}",
            PlantType = "Manufacturing",
            Address = "Primary plant address",
            AnnualCapacity = 1000,
            EmployeeCount = 30,
            IsPrimary = true,
            Status = "Active",
            IsVerified = true,
            CreatedAt = now
        });
        await db.SaveChangesAsync();
        return industryId;
    }
}
