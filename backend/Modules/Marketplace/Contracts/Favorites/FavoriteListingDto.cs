using backend.DTOs.Marketplace;
namespace backend.DTOs.Favorites;
/// <summary>Represents a listing saved by the current user.</summary>
public class FavoriteListingDto
{
    public Guid FavoriteId { get; set; }
    public MarketplaceListingDto Listing { get; set; } = new();
    public DateTime FavoritedAt { get; set; }
}
