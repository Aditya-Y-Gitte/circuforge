using backend.DTOs.Industry;
using backend.Security;
using backend.Services.Industries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

/// <summary>Exposes authenticated industry-profile operations.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/industry")]
[Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
public class IndustryController : ControllerBase
{
    private readonly IIndustryService _service;
    /// <summary>Initializes the controller.</summary>
    public IndustryController(IIndustryService service) =>
        _service = service ?? throw new ArgumentNullException(nameof(service));

    /// <summary>Gets the current user's company profile.</summary>
    [HttpGet("profile")]
    [ProducesResponseType(typeof(IndustryProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IndustryProfileDto>> GetProfileAsync() =>
        Ok(await _service.GetCurrentProfileAsync());

    /// <summary>Updates the current user's editable company-profile data.</summary>
    [HttpPut("profile")]
    [ProducesResponseType(typeof(IndustryProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IndustryProfileDto>> UpdateProfileAsync(
        [FromBody] UpdateIndustryProfileDto dto) =>
        Ok(await _service.UpdateCurrentProfileAsync(dto));
}
