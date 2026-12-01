using backend.DTOs.Inquiries;
using backend.Security;
using backend.Services.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/waste/listings/{listingId:guid}/inquiries")]
public sealed class MarketplaceInquiriesController : ControllerBase
{
    private readonly IMarketplaceInquiryService _service;

    public MarketplaceInquiriesController(IMarketplaceInquiryService service) =>
        _service = service ?? throw new ArgumentNullException(nameof(service));

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
    public async Task<ActionResult<List<MarketplaceInquiryDto>>> List(Guid listingId) =>
        Ok(await _service.GetForOwnedListingAsync(listingId));

    [HttpPost]
    public async Task<ActionResult<MarketplaceInquiryDto>> Create(
        Guid listingId,
        CreateMarketplaceInquiryDto request)
    {
        var inquiry = await _service.CreateAsync(listingId, request);
        return Created(
            $"/api/v1/waste/listings/{listingId}/inquiries",
            inquiry);
    }
}
