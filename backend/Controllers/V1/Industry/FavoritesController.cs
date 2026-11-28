using backend.DTOs.Favorites;
using backend.Services.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace backend.Controllers; [ApiController][Authorize][Route("api/marketplace/favorites")] public class FavoritesController : ControllerBase { private readonly IFavoriteListingService _s; public FavoritesController(IFavoriteListingService s) => _s = s; [HttpPost("{listingId:guid}")] public async Task<ActionResult<AddFavoriteResultDto>> Add(Guid listingId) => Ok(await _s.AddFavoriteAsync(listingId)); [HttpGet] public async Task<ActionResult<FavoriteListResponseDto>> List() => Ok(await _s.GetCurrentUserFavoritesAsync()); }