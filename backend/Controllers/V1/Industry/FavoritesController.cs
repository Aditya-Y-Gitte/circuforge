using backend.DTOs.Favorites;
using backend.Security;
using backend.Services.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
[Route("api/marketplace/favorites")]
public class FavoritesController : ControllerBase
{
    private readonly IFavoriteListingService _service;

    public FavoritesController(IFavoriteListingService service) =>
        _service = service;

    [HttpPost("{listingId:guid}")]
    public async Task<ActionResult<AddFavoriteResultDto>> Add(Guid listingId) =>
        Ok(await _service.AddFavoriteAsync(listingId));

    [HttpGet]
    public async Task<ActionResult<FavoriteListResponseDto>> List() =>
        Ok(await _service.GetCurrentUserFavoritesAsync());
}
