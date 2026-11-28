using System.Text.Json;

namespace backend.Middleware;

/// <summary>Converts known application exceptions into structured HTTP errors.</summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    /// <summary>Initializes the middleware.</summary>
    public ExceptionMiddleware(RequestDelegate next) => _next = next;

    /// <summary>Invokes the next middleware and handles failures.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        try { await _next(context); }
        catch (Exception ex)
        {
            var status = ex switch
            {
                ArgumentException => StatusCodes.Status400BadRequest,
                UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
                KeyNotFoundException => StatusCodes.Status404NotFound,
                InvalidOperationException => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status500InternalServerError
            };
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/problem+json";
            var body = new
            {
                status,
                title = status switch
                {
                    400 => "Validation error",
                    401 => "Unauthorized",
                    404 => "Resource not found",
                    409 => "Conflict",
                    _ => "Server error"
                },
                detail = status == 500 ? "An unexpected error occurred." : ex.Message,
                traceId = context.TraceIdentifier
            };
            await context.Response.WriteAsync(JsonSerializer.Serialize(body));
        }
    }
}
