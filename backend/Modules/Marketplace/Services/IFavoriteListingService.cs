using backend.DTOs.Favorites;
namespace backend.Services.Marketplace;
/// <summary>Defines current-user favorite operations.</summary>
public interface IFavoriteListingService
{
    Task<AddFavoriteResultDto> AddFavoriteAsync(Guid listingId);
    Task<FavoriteListResponseDto> GetCurrentUserFavoritesAsync();
}
