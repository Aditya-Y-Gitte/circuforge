using backend.DTOs.Common;
using backend.Security;
using backend.DTOs.WasteInventory;
using backend.Services.Waste;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/waste/inventory")]
public class WasteInventoryController : ControllerBase
{
    private readonly IWasteInventoryService _service;

    public WasteInventoryController(IWasteInventoryService service) =>
        _service = service;

    [HttpGet]
    public async Task<ActionResult<PaginationResponseDto<WasteInventoryDto>>> Get(
        [FromQuery] WasteInventorySearchDto query,
        CancellationToken cancellationToken) =>
        Ok(await _service.GetCurrentIndustryInventoryAsync(
            query,
            cancellationToken));
}
