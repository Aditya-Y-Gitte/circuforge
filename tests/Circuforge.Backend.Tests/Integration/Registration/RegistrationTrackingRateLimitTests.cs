using System.Net;
using System.Net.Http.Json;
using backend.DTOs.Industry;
using backend.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Circuforge.Backend.Tests;

public sealed class RegistrationTrackingRateLimitTests
    : IClassFixture<CircuforgeApplicationFactory>
{
    private const string UnknownApplicationReference = "REG-UNKNOWN";
    private const string InvalidTrackingSecret = "invalid-secret";
    private readonly CircuforgeApplicationFactory _factory;

    public RegistrationTrackingRateLimitTests(
        CircuforgeApplicationFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task TrackingRejectsRequestsOverTheAnonymousLimit()
    {
        var client = _factory.CreateClient();
        var request = new RegistrationTrackingRequestDto
        {
            ApplicationReference = UnknownApplicationReference,
            TrackingSecret = InvalidTrackingSecret
        };

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/v1/registrations/tracking",
                request);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        var throttledResponse = await client.PostAsJsonAsync(
            "/api/v1/registrations/tracking",
            request);

        Assert.Equal(HttpStatusCode.TooManyRequests, throttledResponse.StatusCode);
    }

    [Fact]
    public async Task SubmissionRejectsRequestsOverTheAnonymousLimit()
    {
        var sectorId = await _factory.GetOrCreateSectorAsync("Throttled Submission");
        var client = _factory.CreateClient();
        var request = RegistrationRequestData.Create(sectorId);

        for (var attempt = 0; attempt < 100; attempt++)
        {
            _ = await client.PostAsJsonAsync("/api/v1/registrations", request);
        }

        using var beforeScope = _factory.Services.CreateScope();
        var beforeDb = beforeScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var countBeforeThrottledRequest =
            await beforeDb.RegistrationApplications.CountAsync();

        var throttled = await client.PostAsJsonAsync(
            "/api/v1/registrations",
            request);

        Assert.Equal(HttpStatusCode.TooManyRequests, throttled.StatusCode);

        using var afterScope = _factory.Services.CreateScope();
        var afterDb = afterScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(
            countBeforeThrottledRequest,
            await afterDb.RegistrationApplications.CountAsync());
    }
}
