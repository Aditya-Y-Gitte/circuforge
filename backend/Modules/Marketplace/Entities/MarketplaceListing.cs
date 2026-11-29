using backend.Models.Common;
using backend.Models.Exchange;
using backend.Models.Waste;

namespace backend.Models.Marketplace;

/// <summary>
/// Marketplace listing published by an industry.
///
/// Listings make waste inventory visible
/// to buyers, recommendation engines,
/// government regulators and exchange matching.
///
/// A single inventory may create multiple listings
/// throughout its lifecycle.
///
/// Example:
///
/// Blast Furnace Slag
/// Quantity : 500 T
/// Price    : ₹1,250 / T
/// </summary>
public class MarketplaceListing : AuditableEntity
{
    /// <summary>
    /// Source inventory.
    /// </summary>
    public Guid WasteInventoryId { get; set; }

    /// <summary>
    /// Waste inventory navigation.
    /// </summary>
    public WasteInventory WasteInventory { get; set; }
        = null!;

    /// <summary>
    /// Listing reference number.
    ///
    /// Example:
    /// LST-2026-000458
    /// </summary>
    public string ListingCode { get; set; }
        = string.Empty;

    /// <summary>
    /// Marketplace title.
    ///
    /// Example:
    /// High Grade Blast Furnace Slag
    /// </summary>
    public string Title { get; set; }
        = string.Empty;

    /// <summary>
    /// Public listing description.
    /// </summary>
    public string Description { get; set; }
        = string.Empty;

    /// <summary>
    /// Quantity available for sale.
    /// </summary>
    public decimal AvailableQuantity { get; set; }

    /// <summary>
    /// Reserved quantity.
    ///
    /// Reserved through:
    /// - Proposals
    /// - Agreements
    /// - Transactions
    /// </summary>
    public decimal ReservedQuantity { get; set; }

    /// <summary>
    /// Unit selling price.
    /// </summary>
    public decimal PricePerUnit { get; set; }

    /// <summary>
    /// Minimum order quantity.
    /// </summary>
    public decimal MinimumOrderQuantity { get; set; }

    /// <summary>
    /// Marketplace publish date.
    /// </summary>
    public DateOnly PublishDate { get; set; }

    /// <summary>
    /// Marketplace expiration date.
    /// </summary>
    public DateOnly ExpiryDate { get; set; }

    /// <summary>
    /// Listing lifecycle state.
    ///
    /// Draft
    /// Published
    /// Reserved
    /// Sold
    /// Expired
    /// Archived
    /// </summary>
    public string Status { get; set; }
        = MarketplaceListingStatuses.Draft;

    /// <summary>
    /// Indicates if listing
    /// is visible publicly.
    /// </summary>
    public bool IsPublished { get; set; }

    /// <summary>
    /// Total buyer views.
    /// </summary>
    public int TotalViews { get; set; }

    /// <summary>
    /// Total buyer inquiries.
    /// </summary>
    public int TotalInquiries { get; set; }

    /// <summary>
    /// PostgreSQL transaction identifier used for optimistic concurrency.
    /// </summary>
    public uint Version { get; private set; }

    /// <summary>
    /// User favorites.
    /// </summary>
    public ICollection<FavoriteListing> Favorites
    { get; set; } = new List<FavoriteListing>();

    /// <summary>
    /// Buyer inquiries.
    /// </summary>
    public ICollection<MarketplaceInquiry> Inquiries
    { get; set; } = new List<MarketplaceInquiry>();

    /// <summary>
    /// Listing views.
    /// </summary>
    public ICollection<MarketplaceView> Views
    { get; set; } = new List<MarketplaceView>();

    /// <summary>
    /// Circular exchange matches.
    /// </summary>
    public ICollection<ExchangeMatch> ExchangeMatches
    { get; set; } = new List<ExchangeMatch>();
}
