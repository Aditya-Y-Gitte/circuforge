
using backend.DTOs.Government.IndustryRegistry;
using backend.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using backend.Services.Government;
using backend.Controllers.Government;

/// <summary>
/// Provides government industry registry operations.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/government/industry-registry")]
public class GovernmentIndustryRegistryController : ControllerBase
{
    private readonly IIndustryRegistryService _service;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="GovernmentIndustryRegistryController"/>.
    /// </summary>
    /// <param name="service">
    /// Industry registry service dependency.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when service is null.
    /// </exception>
    public GovernmentIndustryRegistryController(
        IIndustryRegistryService service)
    {
        _service = service
            ?? throw new ArgumentNullException(nameof(service));
    }

    /// <summary>
    /// Retrieves industry registry data based on filters.
    /// </summary>
    /// <param name="filter">
    /// Industry filter criteria.
    /// </param>
    /// <returns>
    /// Industry registry information.
    /// </returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetIndustries(
        [FromQuery] IndustryRegistryFilterDto filter)
    {
        filter ??= new IndustryRegistryFilterDto();

        var result =
            await _service.GetIndustriesAsync(filter);

        return Ok(result);
    }

    /// <summary>
    /// Retrieves detailed information for a specific industry.
    /// </summary>
    /// <param name="id">
    /// Industry identifier.
    /// </param>
    /// <returns>
    /// Industry details if found.
    /// </returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetails(
        Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(
                "Industry Id is required.");
        }

        var result =
            await _service.GetIndustryDetailsAsync(id);

        if (result is null)
        {
            return NotFound(
                $"Industry with Id '{id}' was not found.");
        }

        return Ok(result);
    }
}
