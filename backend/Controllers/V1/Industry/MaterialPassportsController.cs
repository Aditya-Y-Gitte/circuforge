using backend.DTOs.MaterialPassports;
using backend.Security;
using backend.Services.Waste;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/waste/inventory/{inventoryId:guid}/material-passport")]
public sealed class MaterialPassportsController : ControllerBase
{
    private readonly IMaterialPassportService _service;

    public MaterialPassportsController(IMaterialPassportService service) =>
        _service = service ?? throw new ArgumentNullException(nameof(service));

    [HttpGet]
    public async Task<ActionResult<MaterialPassportDto>> Get(Guid inventoryId)
    {
        var passport = await _service.GetForInventoryAsync(inventoryId);
        return passport is null ? NotFound() : Ok(passport);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
    public async Task<ActionResult<MaterialPassportDto>> Create(
        Guid inventoryId,
        CreateMaterialPassportDto request)
    {
        var passport = await _service.CreateForInventoryAsync(inventoryId, request);
        return CreatedAtAction(nameof(Get), new { inventoryId }, passport);
    }

    [HttpPut]
    [Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
    public async Task<ActionResult<MaterialPassportDto>> Update(
        Guid inventoryId,
        UpdateMaterialPassportDto request) =>
        Ok(await _service.UpdateForInventoryAsync(inventoryId, request));
}
