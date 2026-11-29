using backend.DTOs.Inquiries;

namespace backend.Services.Marketplace;

/// <summary>Defines buyer inquiries for marketplace listings.</summary>
public interface IMarketplaceInquiryService
{
    Task<MarketplaceInquiryDto> CreateAsync(
        Guid listingId,
        CreateMarketplaceInquiryDto request);

    Task<List<MarketplaceInquiryDto>> GetForOwnedListingAsync(Guid listingId);
}
