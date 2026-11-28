using backend.DTOs.Marketplace;
using backend.Services.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace backend.Controllers; [ApiController][Authorize][Route("api/marketplace/listings")] public class MarketplaceController : ControllerBase { private readonly IMarketplaceListingService _s; public MarketplaceController(IMarketplaceListingService s) => _s = s; [HttpGet] public async Task<ActionResult<MarketplaceListResponseDto>> Browse([FromQuery] MarketplaceSearchDto q) => Ok(await _s.BrowseAsync(q)); }