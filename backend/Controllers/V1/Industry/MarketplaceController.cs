using backend.DTOs.Marketplace;
using backend.Security;
using backend.Services.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/marketplace/listings")]
public class MarketplaceController : ControllerBase
{
    private readonly IMarketplaceListingService _service;

    public MarketplaceController(IMarketplaceListingService service) =>
        _service = service;

    [HttpGet]
    public async Task<ActionResult<MarketplaceListResponseDto>> Browse(
        [FromQuery] MarketplaceSearchDto query) =>
        Ok(await _service.BrowseAsync(query));
}
