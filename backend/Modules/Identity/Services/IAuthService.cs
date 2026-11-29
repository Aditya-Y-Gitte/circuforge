using backend.DTOs.Auth;
using backend.DTOs.Common;

namespace backend.Services.Auth;

/// <summary>
/// Defines authentication, session-management, and password
/// lifecycle operations.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Authenticates a user using their credentials and selected role.
    /// </summary>
    Task<LoginResponseDto> LoginAsync(
        LoginRequestDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Rotates a valid refresh token and returns a replacement
    /// access-token and refresh-token pair.
    /// </summary>
    Task<RefreshTokenResponseDto> RefreshTokenAsync(
        RefreshTokenDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes the specified refresh-token session.
    /// </summary>
    Task<OperationResultDto> LogoutAsync(
        RefreshTokenDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins password recovery without revealing whether
    /// the supplied email is registered.
    /// </summary>
    Task<OperationResultDto> ForgotPasswordAsync(
        ForgotPasswordDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Issues a short-lived reset code to an authorized administrator for
    /// delivery to a user through an independently verified channel.
    /// </summary>
    Task<AdministrativePasswordResetDto> IssueAdministrativePasswordResetAsync(
        Guid targetUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resets a password using an unexpired, unused reset token.
    /// </summary>
    Task<OperationResultDto> ResetPasswordAsync(
        ResetPasswordDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the current authenticated user's password.
    /// </summary>
    Task<OperationResultDto> ChangePasswordAsync(
        ChangePasswordDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the current authenticated user's session profile.
    /// </summary>
    Task<CurrentUserDto> GetCurrentUserAsync(
        CancellationToken cancellationToken = default);
}
