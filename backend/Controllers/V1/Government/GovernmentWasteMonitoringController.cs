
using backend.DTOs.Government.WasteMonitoring;
using backend.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using backend.Services.Government;
namespace backend.Controllers.Government;

/// <summary>
/// Provides waste monitoring, waste movement,
/// and waste analytics APIs for government users.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/government/waste-monitoring")]
public class GovernmentWasteMonitoringController : ControllerBase
{
    private readonly IWasteMonitoringService _service;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="GovernmentWasteMonitoringController"/>.
    /// </summary>
    /// <param name="service">
    /// Waste monitoring service dependency.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when service is null.
    /// </exception>
    public GovernmentWasteMonitoringController(
        IWasteMonitoringService service)
    {
        _service = service
            ?? throw new ArgumentNullException(nameof(service));
    }

    /// <summary>
    /// Retrieves waste monitoring dashboard information.
    /// </summary>
    /// <param name="filter">
    /// Waste monitoring filter criteria.
    /// </param>
    /// <returns>
    /// Waste monitoring analytics and metrics.
    /// </returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetMonitoring(
        [FromQuery] WasteMonitoringFilterDto filter)
    {
        filter ??= new WasteMonitoringFilterDto();

        var result =
            await _service.GetWasteMonitoringAsync(filter);

        return Ok(result);
    }

    /// <summary>
    /// Retrieves detailed information for a specific
    /// waste movement transaction.
    /// </summary>
    /// <param name="id">
    /// Waste movement identifier.
    /// </param>
    /// <returns>
    /// Waste movement details.
    /// </returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMovement(
        Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(
                "Movement Id is required.");
        }

        var result =
            await _service.GetMovementDetailsAsync(id);

        if (result is null)
        {
            return NotFound(
                $"Waste movement with Id '{id}' was not found.");
        }

        return Ok(result);
    }
}
