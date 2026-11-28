using System.Net;
using System.Net.Http.Json;
using backend.DTOs.Industry;
using Xunit;

namespace Circuforge.Authorization.Tests;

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
                "/api/registrations/tracking",
                request);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        var throttledResponse = await client.PostAsJsonAsync(
            "/api/registrations/tracking",
            request);

        Assert.Equal(HttpStatusCode.TooManyRequests, throttledResponse.StatusCode);
    }
}
