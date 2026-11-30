using backend.DTOs.Plants;
using backend.Modules.Registration.Contracts;
using backend.Security;
using backend.Services.Government;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers.V1.Government;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentOfficer)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/government/facilities")]
public sealed class FacilityVerificationController : ControllerBase
{
    private readonly IFacilityVerificationService _service;

    public FacilityVerificationController(IFacilityVerificationService service) =>
        _service = service ?? throw new ArgumentNullException(nameof(service));

    [HttpPost("{plantId:guid}/verify")]
    [ProducesResponseType(typeof(PlantDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlantDto>> VerifyAsync(
        Guid plantId,
        [FromBody] FacilityVerificationDto? request,
        CancellationToken cancellationToken) =>
        Ok(await _service.VerifyAsync(
            plantId,
            request?.Notes,
            cancellationToken));

    [HttpPost("{plantId:guid}/reject")]
    [ProducesResponseType(typeof(PlantDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlantDto>> RejectAsync(
        Guid plantId,
        [FromBody] FacilityVerificationDto? request,
        CancellationToken cancellationToken) =>
        Ok(await _service.RejectAsync(
            plantId,
            request?.Notes,
            cancellationToken));
}
