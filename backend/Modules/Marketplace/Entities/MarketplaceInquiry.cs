using backend.Models.Common;
using backend.Models.Identity;

namespace backend.Models.Marketplace;

/// <summary>
/// Represents buyer interest in a listing.
///
/// Inquiries are generated before
/// proposals and transactions.
///
/// Workflow:
///
/// Listing
///   ↓
/// Inquiry
///   ↓
/// Proposal
///   ↓
/// Agreement
/// </summary>
public class MarketplaceInquiry : AuditableEntity
{
    /// <summary>
    /// Marketplace listing.
    /// </summary>
    public Guid MarketplaceListingId { get; set; }

    /// <summary>
    /// Listing navigation.
    /// </summary>
    public MarketplaceListing MarketplaceListing
    { get; set; } = null!;

    /// <summary>
    /// User submitting inquiry.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// User navigation.
    /// </summary>
    public User User { get; set; }
        = null!;

    /// <summary>
    /// Interested company name.
    ///
    /// Stored historically so inquiry
    /// remains valid even if company data changes.
    /// </summary>
    public string CompanyName { get; set; }
        = string.Empty;

    /// <summary>
    /// Inquiry message.
    /// </summary>
    public string Message { get; set; }
        = string.Empty;

    /// <summary>
    /// Quantity requested by buyer.
    /// </summary>
    public decimal RequestedQuantity { get; set; }

    /// <summary>
    /// Buyer offered price.
    /// </summary>
    public decimal? OfferedPricePerUnit { get; set; }

    /// <summary>
    /// Current inquiry state.
    ///
    /// Open
    /// Replied
    /// Closed
    /// ConvertedToProposal
    /// </summary>
    public string Status { get; set; }
        = "Open";

    /// <summary>
    /// Inquiry creation timestamp.
    /// </summary>
    public DateTime InquiryDate { get; set; }
        = DateTime.UtcNow;
}
