using backend.Models.Identity;

namespace backend.Services.Auth;

/// <summary>
/// Delivers a raw, single-use password-reset token to the account owner.
/// Implementations must never persist or log the raw token.
/// </summary>
public interface IPasswordResetDeliveryService
{
    /// <summary>Delivers a password-reset token using a trusted channel.</summary>
    Task SendAsync(
        User user,
        string rawToken,
        CancellationToken cancellationToken = default);
}
