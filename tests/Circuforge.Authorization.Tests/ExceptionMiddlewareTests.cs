using System.Text.Json;
using backend.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class ExceptionMiddlewareTests
{
    [Fact]
    public async Task ConcurrencyFailureReturnsProblemDetailsConflict()
    {
        var context = new DefaultHttpContext();
        context.TraceIdentifier = "test-trace-id";
        context.Request.Path = "/api/resource";
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        var middleware = new ExceptionMiddleware(
            _ => throw new DbUpdateConcurrencyException("Stale write."),
            NullLogger<ExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);

        responseBody.Position = 0;
        using var problem = await JsonDocument.ParseAsync(responseBody);
        Assert.Equal(409, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Conflict", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal("/api/resource", problem.RootElement.GetProperty("instance").GetString());
        Assert.Equal(
            "test-trace-id",
            problem.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task UnauthorizedWrapperPreservesStatusOverInnerConcurrencyFailure()
    {
        var context = new DefaultHttpContext();
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        var middleware = new ExceptionMiddleware(
            _ => throw new UnauthorizedAccessException(
                "The refresh token is invalid.",
                new DbUpdateConcurrencyException("Concurrent rotation.")),
            NullLogger<ExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);

        responseBody.Position = 0;
        using var problem = await JsonDocument.ParseAsync(responseBody);
        Assert.Equal(401, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(
            "The refresh token is invalid.",
            problem.RootElement.GetProperty("detail").GetString());
    }
}
