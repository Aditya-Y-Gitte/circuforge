using System.Net;
using System.Net.Http.Json;
using backend.Data;
using backend.DTOs.Industry;
using backend.Modules.Registration.Contracts;
using backend.Models.Registration;
using backend.Modules.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class RegistrationReviewWorkflowTests
    : IClassFixture<CircuforgeApplicationFactory>
{
    private readonly CircuforgeApplicationFactory _factory;

    public RegistrationReviewWorkflowTests(CircuforgeApplicationFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task GovernmentOfficerCanRequestInformationWithSeparateRemarks()
    {
        var applicationId = await SubmitPaperApplicationAsync();
        var officerClient = CreateGovernmentOfficerClient();

        var queueResponse = await officerClient.GetAsync(
            "/api/v1/government/registration-applications");
        var queue = await queueResponse.Content
            .ReadFromJsonAsync<List<RegistrationApplicationQueueItemDto>>();

        Assert.Equal(HttpStatusCode.OK, queueResponse.StatusCode);
        Assert.Contains(queue!, item => item.Id == applicationId);

        var detailResponse = await officerClient.GetAsync(
            $"/api/v1/government/registration-applications/{applicationId}");
        var detail = await detailResponse.Content
            .ReadFromJsonAsync<RegistrationApplicationDetailDto>();

        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        Assert.NotNull(detail);
        Assert.Equal(RegistrationApplicationStatuses.Submitted, detail!.Status);

        var reviewResponse = await officerClient.PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/start-review",
            content: null);
        var reviewed = await reviewResponse.Content
            .ReadFromJsonAsync<RegistrationApplicationDetailDto>();

        Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);
        Assert.NotNull(reviewed);
        Assert.Equal(RegistrationApplicationStatuses.UnderReview, reviewed!.Status);

        var informationRequest = new RequestRegistrationInformationDto
        {
            ApplicantVisibleMessage = "Please provide the current operating permit.",
            InternalRemarks = "Verify permit number against the government registry."
        };
        var informationResponse = await officerClient.PostAsJsonAsync(
            $"/api/v1/government/registration-applications/{applicationId}/information-requests",
            informationRequest);
        var awaitingInformation = await informationResponse.Content
            .ReadFromJsonAsync<RegistrationApplicationDetailDto>();

        Assert.Equal(HttpStatusCode.OK, informationResponse.StatusCode);
        Assert.NotNull(awaitingInformation);
        Assert.Equal(
            RegistrationApplicationStatuses.MoreInformationRequired,
            awaitingInformation!.Status);

        var historyResponse = await officerClient.GetAsync(
            $"/api/v1/government/registration-applications/{applicationId}/history");
        var history = await historyResponse.Content
            .ReadFromJsonAsync<List<RegistrationApplicationHistoryItemDto>>();

        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
        Assert.NotNull(history);
        Assert.Collection(
            history!,
            item => Assert.Equal(RegistrationApplicationStatuses.Submitted, item.NewStatus),
            item => Assert.Equal(RegistrationApplicationStatuses.UnderReview, item.NewStatus),
            item =>
            {
                Assert.Equal(
                    RegistrationApplicationStatuses.MoreInformationRequired,
                    item.NewStatus);
                Assert.Equal(
                    informationRequest.ApplicantVisibleMessage,
                    item.ApplicantVisibleRemarks);
            });
        Assert.DoesNotContain(
            history,
            item => item.ApplicantVisibleRemarks == informationRequest.InternalRemarks);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var storedRequest = await db.RegistrationInformationRequests.SingleAsync(
            request => request.RegistrationApplicationId == applicationId);
        var audit = await db.AuditLogs.SingleAsync(log =>
            log.EntityId == applicationId &&
            log.Action == "RegistrationOfficerRemark");

        Assert.Equal(informationRequest.ApplicantVisibleMessage, storedRequest.RequestDetails);
        Assert.DoesNotContain(informationRequest.InternalRemarks, audit.Description);
        Assert.Contains(informationRequest.InternalRemarks, audit.NewValuesJson);
    }

    [Fact]
    public async Task ReviewEnforcesTheStatusTransitionMatrix()
    {
        var applicationId = await SubmitPaperApplicationAsync();
        var officerClient = CreateGovernmentOfficerClient();
        var rejectRequest = new RejectRegistrationApplicationDto
        {
            ApplicantVisibleReason = "The registration cannot be accepted."
        };

        var prematureReject = await officerClient.PostAsJsonAsync(
            $"/api/v1/government/registration-applications/{applicationId}/reject",
            rejectRequest);

        Assert.Equal(HttpStatusCode.Conflict, prematureReject.StatusCode);

        var startReview = await officerClient.PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/start-review",
            content: null);
        var rejection = await officerClient.PostAsJsonAsync(
            $"/api/v1/government/registration-applications/{applicationId}/reject",
            rejectRequest);
        var rejected = await rejection.Content
            .ReadFromJsonAsync<RegistrationApplicationDetailDto>();

        Assert.Equal(HttpStatusCode.OK, startReview.StatusCode);
        Assert.Equal(HttpStatusCode.OK, rejection.StatusCode);
        Assert.NotNull(rejected);
        Assert.Equal(RegistrationApplicationStatuses.Rejected, rejected!.Status);
        Assert.NotNull(rejected.DecisionAt);
    }

    [Fact]
    public async Task ApplicantResubmissionReturnsRequestedInformationToReview()
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var submissionResponse = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations",
            RegistrationRequestData.Create(paperSectorId));
        var submission = await submissionResponse.Content
            .ReadFromJsonAsync<IndustryRegistrationResponseDto>();

        Assert.Equal(HttpStatusCode.Created, submissionResponse.StatusCode);
        Assert.NotNull(submission);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var applicationId = await db.RegistrationApplications
            .Where(application =>
                application.ApplicationReference == submission!.ApplicationReference)
            .Select(application => application.Id)
            .SingleAsync();

        var officerClient = CreateGovernmentOfficerClient();
        await officerClient.PostAsync(
            $"/api/v1/government/registration-applications/{applicationId}/start-review",
            content: null);
        await officerClient.PostAsJsonAsync(
            $"/api/v1/government/registration-applications/{applicationId}/information-requests",
            new RequestRegistrationInformationDto
            {
                ApplicantVisibleMessage = "Please provide a current permit.",
                InternalRemarks = "Confirm the permit with the issuing office."
            });
        var informationRequestId = await db.RegistrationInformationRequests
            .Where(request => request.RegistrationApplicationId == applicationId)
            .Select(request => request.Id)
            .SingleAsync();

        var trackingResponse = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations/tracking",
            new RegistrationTrackingRequestDto
            {
                ApplicationReference = submission.ApplicationReference,
                TrackingSecret = submission.TrackingSecret
            });
        var tracking = await trackingResponse.Content
            .ReadFromJsonAsync<RegistrationTrackingResponseDto>();

        Assert.Equal(HttpStatusCode.OK, trackingResponse.StatusCode);
        Assert.NotNull(tracking);
        var applicantRequest = Assert.Single(tracking!.InformationRequests);
        Assert.Equal(informationRequestId, applicantRequest.Id);
        Assert.Equal("Please provide a current permit.", applicantRequest.RequestDetails);
        Assert.Equal("OPEN", applicantRequest.Status);
        Assert.Null(applicantRequest.ApplicantResponse);
        Assert.Contains(
            tracking.StatusHistory,
            item =>
                item.NewStatus == RegistrationApplicationStatuses.MoreInformationRequired &&
                item.ApplicantVisibleRemarks == "Please provide a current permit.");
        var trackingJson = await trackingResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Confirm the permit with the issuing office.", trackingJson);

        var resubmissionResponse = await _factory.CreateClient().PostAsJsonAsync(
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
        var resubmitted = await resubmissionResponse.Content
            .ReadFromJsonAsync<RegistrationApplicationDetailDto>();

        Assert.Equal(HttpStatusCode.OK, resubmissionResponse.StatusCode);
        Assert.NotNull(resubmitted);
        Assert.Equal(RegistrationApplicationStatuses.UnderReview, resubmitted!.Status);

        var detailResponse = await officerClient.GetAsync(
            $"/api/v1/government/registration-applications/{applicationId}");
        var reviewerDetail = await detailResponse.Content
            .ReadFromJsonAsync<RegistrationApplicationDetailDto>();

        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        Assert.NotNull(reviewerDetail);
        var reviewedRequest = Assert.Single(reviewerDetail!.InformationRequests);
        Assert.Equal(informationRequestId, reviewedRequest.Id);
        Assert.Equal("RESPONDED", reviewedRequest.Status);
        Assert.Equal(
            "The renewed permit has been uploaded.",
            reviewedRequest.ApplicantResponse);
        Assert.NotNull(reviewedRequest.RespondedAt);

        var informationRequest = await db.RegistrationInformationRequests
            .SingleAsync(request =>
                request.RegistrationApplicationId == applicationId);
        var history = await db.RegistrationApplicationStatusHistory
            .Where(item => item.RegistrationApplicationId == applicationId)
            .OrderBy(item => item.CreatedAt)
            .ToListAsync();

        Assert.Equal("RESPONDED", informationRequest.Status);
        Assert.Equal(
            "The renewed permit has been uploaded.",
            informationRequest.ApplicantResponse);
        Assert.Equal(RegistrationApplicationStatuses.MoreInformationRequired,
            history[^1].PreviousStatus);
        Assert.Equal(RegistrationApplicationStatuses.UnderReview,
            history[^1].NewStatus);
    }

    [Fact]
    public async Task AnonymousCallerCannotAccessGovernmentReviewQueue()
    {
        var response = await _factory.CreateClient().GetAsync(
            "/api/v1/government/registration-applications");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private HttpClient CreateGovernmentOfficerClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            AuthRoles.GovernmentOfficer);
        return client;
    }

    private async Task<Guid> SubmitPaperApplicationAsync()
    {
        var paperSectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations",
            RegistrationRequestData.Create(paperSectorId));
        var submission = await response.Content
            .ReadFromJsonAsync<IndustryRegistrationResponseDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(submission);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.RegistrationApplications
            .Where(application =>
                application.ApplicationReference == submission!.ApplicationReference)
            .Select(application => application.Id)
            .SingleAsync();
    }
}
