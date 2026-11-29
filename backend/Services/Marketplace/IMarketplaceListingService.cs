using backend.DTOs.Marketplace;
namespace backend.Services.Marketplace;
/// <summary>Defines listing creation, details, update, status, and browsing operations.</summary>
public interface IMarketplaceListingService
{
    Task<MarketplaceListingDto> CreateOwnedListingAsync(CreateMarketplaceListingDto dto);
    Task<MarketplaceListingDetailsDto> GetVisibleDetailsAsync(Guid listingId);
    Task<MarketplaceListingDto> UpdateOwnedListingAsync(Guid listingId, UpdateMarketplaceListingDto dto);
    Task<ListingStatusResultDto> ChangeOwnedStatusAsync(
        Guid listingId,
        ChangeMarketplaceListingStatusDto dto,
        CancellationToken cancellationToken = default);
    Task<MarketplaceListResponseDto> BrowseAsync(MarketplaceSearchDto request);
    Task<MarketplaceListResponseDto> GetCurrentIndustryListingsAsync(MarketplaceSearchDto request);
}
