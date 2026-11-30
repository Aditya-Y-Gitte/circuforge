using System.Reflection;
using backend.DTOs.Analytics;
using backend.Services.Analytics;
using Xunit;

namespace Circuforge.Backend.Tests;

public sealed class IndustryAnalyticsServiceTests
{
    [Fact]
    public void AnalyticsPeriodBoundsUseUtcDateTimeKinds()
    {
        var method = typeof(IndustryAnalyticsService).GetMethod(
            "GetUtcPeriodBounds",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(method);

        var result = Assert.IsType<(DateTime StartUtc, DateTime EndExclusiveUtc)>(
            method.Invoke(null,
            [
                new AnalyticsPeriodDto
                {
                    PeriodStart = new DateOnly(2026, 11, 1),
                    PeriodEnd = new DateOnly(2026, 11, 30)
                }
            ]));

        Assert.Equal(DateTimeKind.Utc, result.StartUtc.Kind);
        Assert.Equal(DateTimeKind.Utc, result.EndExclusiveUtc.Kind);
        Assert.Equal(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            result.EndExclusiveUtc);
    }
}
