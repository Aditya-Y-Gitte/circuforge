using backend.Models.Common;
using backend.Models.Identity;

namespace backend.Models.Marketplace;

/// <summary>
/// Stores user bookmarked listings.
///
/// Allows industries to save
/// interesting marketplace opportunities
/// for future review.
///
/// Example:
///
/// User saves:
/// Blast Furnace Slag listing
///
/// Appears later in:
/// Saved Listings
/// </summary>
public class FavoriteListing : BaseEntity
{
    /// <summary>
    /// User who bookmarked listing.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// User navigation.
    /// </summary>
    public User User { get; set; }
        = null!;

    /// <summary>
    /// Favorited marketplace listing.
    /// </summary>
    public Guid MarketplaceListingId { get; set; }

    /// <summary>
    /// Listing navigation.
    /// </summary>
    public MarketplaceListing MarketplaceListing
    { get; set; } = null!;

    /// <summary>
    /// Timestamp when listing
    /// was added to favorites.
    /// </summary>
    public DateTime FavoritedAt { get; set; }
        = DateTime.UtcNow;
}
