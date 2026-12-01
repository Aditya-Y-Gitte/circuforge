using backend.DTOs.Roles;
using backend.Security;
using backend.Services.Roles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers.V1.Admin;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentSuperAdmin)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/roles")]
[Produces("application/json")]
public sealed class RolesController : ControllerBase
{
    private readonly IRoleService _roleService;

    public RolesController(IRoleService roleService)
    {
        _roleService = roleService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RoleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return Ok(await _roleService.GetAllAsync(cancellationToken));
    }

    [HttpGet("{roleId:guid}")]
    [ProducesResponseType(typeof(RoleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleDto>> GetByIdAsync(
        Guid roleId,
        CancellationToken cancellationToken)
    {
        return Ok(await _roleService.GetByIdAsync(roleId, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(RoleDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<RoleDto>> CreateAsync(
        [FromBody] CreateRoleDto request,
        CancellationToken cancellationToken)
    {
        var role = await _roleService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetByIdAsync),
            new { roleId = role.Id },
            role);
    }

    [HttpPut("{roleId:guid}")]
    [ProducesResponseType(typeof(RoleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleDto>> UpdateAsync(
        Guid roleId,
        [FromBody] CreateRoleDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _roleService.UpdateAsync(
            roleId,
            request,
            cancellationToken));
    }

    [HttpPatch("{roleId:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatusAsync(
        Guid roleId,
        [FromBody] UpdateRoleStatusDto request,
        CancellationToken cancellationToken)
    {
        await _roleService.UpdateStatusAsync(
            roleId,
            request,
            cancellationToken);
        return NoContent();
    }
}
