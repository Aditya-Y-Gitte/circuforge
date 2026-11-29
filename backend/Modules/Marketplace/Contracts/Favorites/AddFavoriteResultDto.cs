namespace backend.DTOs.Favorites;
/// <summary>Represents the result of adding a favorite.</summary>
public class AddFavoriteResultDto
{
    public Guid FavoriteId { get; set; }
    public Guid ListingId { get; set; }
    public DateTime FavoritedAt { get; set; }
}
