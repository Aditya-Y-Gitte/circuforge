using backend.DTOs.Marketplace;
using backend.Security;
using backend.Services.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/waste/listings")]
public class WasteListingsController : ControllerBase
{
    private readonly IMarketplaceListingService _service;

    public WasteListingsController(IMarketplaceListingService service) =>
        _service = service;

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
    public async Task<ActionResult<MarketplaceListingDto>> Create(
        CreateMarketplaceListingDto request)
    {
        var listing = await _service.CreateOwnedListingAsync(request);
        return Created($"/api/v1/waste/listings/{listing.Id}", listing);
    }

    [HttpGet("{listingId:guid}")]
    public async Task<ActionResult<MarketplaceListingDetailsDto>> Details(
        Guid listingId) =>
        Ok(await _service.GetVisibleDetailsAsync(listingId));

    [HttpPut("{listingId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
    public async Task<ActionResult<MarketplaceListingDto>> Update(
        Guid listingId,
        UpdateMarketplaceListingDto request) =>
        Ok(await _service.UpdateOwnedListingAsync(listingId, request));

    [HttpPatch("{listingId:guid}/status")]
    [Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
    public async Task<ActionResult<ListingStatusResultDto>> Status(
        Guid listingId,
        ChangeMarketplaceListingStatusDto request,
        CancellationToken cancellationToken) =>
        Ok(await _service.ChangeOwnedStatusAsync(
            listingId,
            request,
            cancellationToken));
}
