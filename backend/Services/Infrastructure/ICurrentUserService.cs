namespace backend.Services.Infrastructure;

/// <summary>
/// Provides strongly typed access to identity and authorization
/// values from the current authenticated request.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>
    /// Gets a value indicating whether the current request contains
    /// an authenticated user identity.
    /// </summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// Gets the unique identifier of the current user.
    /// </summary>
    /// <exception cref="UnauthorizedAccessException">
    /// Thrown when the user identifier claim is missing or invalid.
    /// </exception>
    Guid UserId { get; }

    /// <summary>
    /// Gets the current user's email address.
    /// </summary>
    /// <exception cref="UnauthorizedAccessException">
    /// Thrown when the email claim is missing.
    /// </exception>
    string Email { get; }

    /// <summary>
    /// Gets the verified role selected for the current session.
    /// </summary>
    /// <exception cref="UnauthorizedAccessException">
    /// Thrown when the selected-role claim is missing.
    /// </exception>
    string Role { get; }

    /// <summary>
    /// Gets the user's associated industry or organization
    /// identifier when one is present.
    /// </summary>
    Guid? IndustryId { get; }
}