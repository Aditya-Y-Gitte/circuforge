using backend.DTOs.Common;
using backend.DTOs.Users;
using backend.Security;
using backend.Services.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers.V1.Admin;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.PasswordResetAdministration)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/users")]
[Produces("application/json")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginationResponseDto<UserDetailsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginationResponseDto<UserDetailsDto>>> GetAllAsync(
        [FromQuery] PaginationRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _userService.GetAllAsync(request, cancellationToken));
    }

    [HttpGet("{userId:guid}")]
    [ProducesResponseType(typeof(UserDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDetailsDto>> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return Ok(await _userService.GetByIdAsync(userId, cancellationToken));
    }

    /// <summary>
    /// Creates a user with an unknown random password and returns a one-time
    /// reset code for handoff through an independently verified channel.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreatedUserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CreatedUserDto>> CreateAsync(
        [FromBody] CreateUserDto request,
        CancellationToken cancellationToken)
    {
        var created = await _userService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetByIdAsync),
            new { userId = created.User.Id },
            created);
    }

    [HttpPut("{userId:guid}")]
    [ProducesResponseType(typeof(UserDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDetailsDto>> UpdateAsync(
        Guid userId,
        [FromBody] UpdateUserDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _userService.UpdateAsync(userId, request, cancellationToken));
    }

    [HttpPatch("{userId:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatusAsync(
        Guid userId,
        [FromBody] UpdateUserStatusDto request,
        CancellationToken cancellationToken)
    {
        await _userService.UpdateStatusAsync(userId, request, cancellationToken);
        return NoContent();
    }

    [HttpPut("{userId:guid}/roles/{roleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignRoleAsync(
        Guid userId,
        Guid roleId,
        CancellationToken cancellationToken)
    {
        await _userService.AssignRoleAsync(userId, roleId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{userId:guid}/roles/{roleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveRoleAsync(
        Guid userId,
        Guid roleId,
        CancellationToken cancellationToken)
    {
        await _userService.RemoveRoleAsync(userId, roleId, cancellationToken);
        return NoContent();
    }
}
