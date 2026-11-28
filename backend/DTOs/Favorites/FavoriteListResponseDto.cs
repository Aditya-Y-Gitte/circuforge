namespace backend.DTOs.Favorites;
/// <summary>Represents the current user's favorite listings.</summary>
public class FavoriteListResponseDto
{
    public List<FavoriteListingDto> Items { get; set; } = new();
}
