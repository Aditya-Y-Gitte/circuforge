using backend.DTOs.Plants;
using backend.Security;
using backend.Services.Industries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

/// <summary>Exposes plant operations scoped to the authenticated industry.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/industry/plants")]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
public class PlantsController : ControllerBase
{
    private readonly IPlantService _service;
    /// <summary>Initializes the controller.</summary>
    public PlantsController(IPlantService service) =>
        _service = service ?? throw new ArgumentNullException(nameof(service));

    /// <summary>Lists plants owned by the current industry.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PlantListResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlantListResponseDto>> GetPlantsAsync(
        CancellationToken cancellationToken) =>
        Ok(new PlantListResponseDto
        {
            Items = await _service.GetCurrentIndustryPlantsAsync(cancellationToken)
        });

    /// <summary>Creates a plant for the current industry.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
    [ProducesResponseType(typeof(PlantDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<PlantDto>> CreatePlantAsync(
        [FromBody] CreatePlantDto dto,
        CancellationToken cancellationToken)
    {
        var plant = await _service.CreateForCurrentIndustryAsync(
            dto,
            cancellationToken);
        return Created($"/api/v1/industry/plants/{plant.Id}", plant);
    }

    /// <summary>Updates a plant owned by the current industry.</summary>
    [HttpPut("{plantId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
    [ProducesResponseType(typeof(PlantDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlantDto>> UpdatePlantAsync(
        Guid plantId,
        [FromBody] UpdatePlantDto dto,
        CancellationToken cancellationToken) =>
        Ok(await _service.UpdateForCurrentIndustryAsync(
            plantId,
            dto,
            cancellationToken));
}
