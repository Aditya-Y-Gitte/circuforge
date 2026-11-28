namespace backend.Services.Infrastructure;

/// <summary>
/// Provides system time using the server's UTC clock.
/// </summary>
public sealed class DateTimeProvider : IDateTimeProvider
{
    /// <inheritdoc />
    public DateTime UtcNow =>
        DateTime.UtcNow;
}