namespace backend.Services.Infrastructure;

/// <summary>
/// Provides the current system time to application services.
/// </summary>
/// <remarks>
/// Using this abstraction prevents business services from depending
/// directly on <see cref="DateTime.UtcNow"/> and makes time-sensitive
/// workflows easier to test.
/// </remarks>
public interface IDateTimeProvider
{
    /// <summary>
    /// Gets the current date and time in Coordinated Universal Time.
    /// </summary>
    DateTime UtcNow { get; }
}