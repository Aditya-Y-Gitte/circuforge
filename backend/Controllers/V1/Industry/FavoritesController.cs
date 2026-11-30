using backend.DTOs.Favorites;
using backend.Security;
using backend.Services.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/marketplace/favorites")]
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
