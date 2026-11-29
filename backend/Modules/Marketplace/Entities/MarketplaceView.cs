using backend.Models.Common;
using backend.Models.Identity;

namespace backend.Models.Marketplace;

/// <summary>
/// Captures listing view analytics.
///
/// Used for:
///
/// - Marketplace KPIs
/// - Recommendation engine
/// - User behavior analytics
/// - Listing performance reports
///
/// Can support both:
/// - Authenticated views
/// - Anonymous views
/// </summary>
public class MarketplaceView : BaseEntity
{
    /// <summary>
    /// Viewed listing.
    /// </summary>
    public Guid MarketplaceListingId { get; set; }

    /// <summary>
    /// Listing navigation.
    /// </summary>
    public MarketplaceListing MarketplaceListing
    { get; set; } = null!;

    /// <summary>
    /// Viewing user.
    ///
    /// Null for anonymous visitors.
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// User navigation.
    /// </summary>
    public User? User { get; set; }

    /// <summary>
    /// IP Address.
    /// Used for analytics.
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// Browser user agent.
    /// </summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// Referrer source.
    ///
    /// Search
    /// Notification
    /// Recommendation
    /// Direct
    /// </summary>
    public string? Source { get; set; }

    /// <summary>
    /// View timestamp.
    /// </summary>
    public DateTime ViewedAt { get; set; }
        = DateTime.UtcNow;
}
