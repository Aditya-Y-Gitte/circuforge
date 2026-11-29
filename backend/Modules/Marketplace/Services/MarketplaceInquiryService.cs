using backend.Data;
using backend.DTOs.Inquiries;
using backend.Models.Marketplace;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Marketplace;

/// <summary>Provides industry-scoped inquiry operations for marketplace listings.</summary>
public sealed class MarketplaceInquiryService : IMarketplaceInquiryService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public MarketplaceInquiryService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<MarketplaceInquiryDto> CreateAsync(
        Guid listingId,
        CreateMarketplaceInquiryDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(listingId, request);
        var industryId = CurrentIndustryId();

        var listing = await _db.MarketplaceListings
            .Include(item => item.WasteInventory)
            .ThenInclude(inventory => inventory.Plant)
            .ThenInclude(plant => plant.Industry)
            .FirstOrDefaultAsync(item =>
                item.Id == listingId &&
                !item.IsDeleted &&
                item.IsPublished &&
                item.Status == MarketplaceListingStatuses.Published &&
                !item.WasteInventory.IsDeleted &&
                !item.WasteInventory.Plant.IsDeleted)
            ?? throw new KeyNotFoundException("Published listing was not found.");

        if (listing.WasteInventory.Plant.IndustryId == industryId)
            throw new InvalidOperationException(
                "An industry cannot inquire about its own listing.");
        var companyName = await _db.Industries.AsNoTracking()
            .Where(industry => industry.Id == industryId && !industry.IsDeleted)
            .Select(industry => industry.CompanyName)
            .FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException(
                "Current industry was not found.");
        if (request.RequestedQuantity >
            listing.AvailableQuantity - listing.ReservedQuantity)
        {
            throw new InvalidOperationException(
                "Requested quantity exceeds the listing's available quantity.");
        }

        var now = _clock.UtcNow;
        var inquiry = new MarketplaceInquiry
        {
            Id = Guid.NewGuid(),
            MarketplaceListingId = listingId,
            UserId = _currentUser.UserId,
            CompanyName = companyName,
            Message = request.Message.Trim(),
            RequestedQuantity = request.RequestedQuantity,
            OfferedPricePerUnit = request.OfferedPricePerUnit,
            Status = "Open",
            InquiryDate = now,
            CreatedAt = now,
            CreatedByUserId = _currentUser.UserId,
            IsDeleted = false
        };
        listing.TotalInquiries++;
        listing.UpdatedAt = now;
        listing.UpdatedByUserId = _currentUser.UserId;

        await _db.MarketplaceInquiries.AddAsync(inquiry);
        await _db.SaveChangesAsync();
        return Map(inquiry);
    }

    public async Task<List<MarketplaceInquiryDto>> GetForOwnedListingAsync(
        Guid listingId)
    {
        if (listingId == Guid.Empty)
            throw new ArgumentException("Listing identifier is required.", nameof(listingId));
        var industryId = CurrentIndustryId();
        var listingExists = await _db.MarketplaceListings.AsNoTracking()
            .AnyAsync(item =>
                item.Id == listingId &&
                !item.IsDeleted &&
                item.WasteInventory.Plant.IndustryId == industryId);
        if (!listingExists)
            throw new KeyNotFoundException(
                "Listing was not found for the current industry.");

        return await _db.MarketplaceInquiries.AsNoTracking()
            .Where(item =>
                item.MarketplaceListingId == listingId &&
                !item.IsDeleted)
            .OrderByDescending(item => item.InquiryDate)
            .Select(item => new MarketplaceInquiryDto
            {
                Id = item.Id,
                MarketplaceListingId = item.MarketplaceListingId,
                UserId = item.UserId,
                CompanyName = item.CompanyName,
                Message = item.Message,
                RequestedQuantity = item.RequestedQuantity,
                OfferedPricePerUnit = item.OfferedPricePerUnit,
                Status = item.Status,
                InquiryDate = item.InquiryDate
            })
            .ToListAsync();
    }

    private Guid CurrentIndustryId() =>
        _currentUser.IsAuthenticated &&
        _currentUser.IndustryId is Guid id &&
        id != Guid.Empty
            ? id
            : throw new UnauthorizedAccessException(
                "Current user is not associated with an industry.");

    private static void ValidateRequest(
        Guid listingId,
        CreateMarketplaceInquiryDto request)
    {
        if (listingId == Guid.Empty)
            throw new ArgumentException("Listing identifier is required.", nameof(listingId));
        if (string.IsNullOrWhiteSpace(request.Message))
            throw new ArgumentException("Inquiry message is required.", nameof(request.Message));
        if (request.RequestedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(request.RequestedQuantity));
        if (request.OfferedPricePerUnit is <= 0)
            throw new ArgumentOutOfRangeException(nameof(request.OfferedPricePerUnit));
    }

    private static MarketplaceInquiryDto Map(MarketplaceInquiry inquiry) => new()
    {
        Id = inquiry.Id,
        MarketplaceListingId = inquiry.MarketplaceListingId,
        UserId = inquiry.UserId,
        CompanyName = inquiry.CompanyName,
        Message = inquiry.Message,
        RequestedQuantity = inquiry.RequestedQuantity,
        OfferedPricePerUnit = inquiry.OfferedPricePerUnit,
        Status = inquiry.Status,
        InquiryDate = inquiry.InquiryDate
    };
}
