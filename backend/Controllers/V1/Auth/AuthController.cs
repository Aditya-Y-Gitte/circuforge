using backend.DTOs.Auth;
using backend.DTOs.Common;
using backend.Security;
using backend.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace backend.Controllers;

/// <summary>
/// Exposes authentication, session, and password lifecycle operations.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
    }

    /// <summary>Authenticates a user for a verified selected role.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting("AuthenticationLogin")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponseDto>> LoginAsync(
        [FromBody] LoginRequestDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _authService.LoginAsync(dto, cancellationToken));
    }

    /// <summary>Rotates a valid refresh token and returns a new token pair.</summary>
    [AllowAnonymous]
    [HttpPost("refresh")]
    [EnableRateLimiting("AuthenticationRefresh")]
    [ProducesResponseType(typeof(RefreshTokenResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RefreshTokenResponseDto>> RefreshAsync(
        [FromBody] RefreshTokenDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _authService.RefreshTokenAsync(dto, cancellationToken));
    }

    /// <summary>Revokes a refresh-token session. The operation is idempotent.</summary>
    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(typeof(OperationResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OperationResultDto>> LogoutAsync(
        [FromBody] RefreshTokenDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _authService.LogoutAsync(dto, cancellationToken));
    }

    /// <summary>Begins password recovery without revealing account existence.</summary>
    [AllowAnonymous]
    [HttpPost("forgot-password")]
    [EnableRateLimiting("AuthenticationRecovery")]
    [ProducesResponseType(typeof(OperationResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OperationResultDto>> ForgotPasswordAsync(
        [FromBody] ForgotPasswordDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _authService.ForgotPasswordAsync(dto, cancellationToken));
    }

    /// <summary>
    /// Issues a one-time reset code to an administrator. The administrator
    /// must hand the code to the user through an independently verified channel.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.PasswordResetAdministration)]
    [HttpPost("admin/password-reset/{userId:guid}")]
    [EnableRateLimiting("AdministrativePasswordReset")]
    [ProducesResponseType(
        typeof(AdministrativePasswordResetDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AdministrativePasswordResetDto>>
        IssueAdministrativePasswordResetAsync(
            Guid userId,
            CancellationToken cancellationToken)
    {
        return Ok(await _authService.IssueAdministrativePasswordResetAsync(
            userId,
            cancellationToken));
    }

    /// <summary>Resets a password using a secure single-use token.</summary>
    [AllowAnonymous]
    [HttpPost("reset-password")]
    [EnableRateLimiting("AuthenticationRecovery")]
    [ProducesResponseType(typeof(OperationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<OperationResultDto>> ResetPasswordAsync(
        [FromBody] ResetPasswordDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _authService.ResetPasswordAsync(dto, cancellationToken));
    }

    /// <summary>Changes the current authenticated user's password.</summary>
    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(typeof(OperationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<OperationResultDto>> ChangePasswordAsync(
        [FromBody] ChangePasswordDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _authService.ChangePasswordAsync(dto, cancellationToken));
    }

    /// <summary>Returns the current authenticated user's session profile.</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(CurrentUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CurrentUserDto>> GetCurrentUserAsync(
        CancellationToken cancellationToken)
    {
        return Ok(await _authService.GetCurrentUserAsync(cancellationToken));
    }
}