using backend.Models.Identity;

namespace backend.Services.Auth;

/// <summary>
/// Safe placeholder used until an email provider is configured.
/// It never logs or exposes password-reset tokens.
/// </summary>
public sealed class UnavailablePasswordResetDeliveryService
    : IPasswordResetDeliveryService
{
    private readonly ILogger<UnavailablePasswordResetDeliveryService> _logger;

    public UnavailablePasswordResetDeliveryService(
        ILogger<UnavailablePasswordResetDeliveryService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public Task SendAsync(
        User user,
        string rawToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        // Never log rawToken. Production should replace this service with
        // Microsoft Graph, Azure Communication Services Email, or SMTP delivery.
        _logger.LogWarning(
            "Password-reset delivery is not configured. Reset token for user {UserId} was not delivered.",
            user.Id);

        throw new InvalidOperationException(
            "Password-reset delivery is not configured.");
    }
}
