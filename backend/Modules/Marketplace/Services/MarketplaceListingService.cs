using System.Linq.Expressions;
using backend.Data;
using backend.DTOs.MaterialPassports;
using backend.DTOs.Marketplace;
using backend.DTOs.WasteCertificates;
using backend.Enums;
using backend.Models.Marketplace;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Marketplace;

/// <summary>
/// Provides industry-owned listing workflows and
/// published marketplace browsing.
/// </summary>
public class MarketplaceListingService : IMarketplaceListingService
{
    private static readonly Dictionary<string, string[]>
        AllowedStatusTransitions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [MarketplaceListingStatuses.Draft] = new[]
            {
                MarketplaceListingStatuses.Published,
                MarketplaceListingStatuses.Archived
            },
            [MarketplaceListingStatuses.Published] = new[]
            {
                MarketplaceListingStatuses.Reserved,
                MarketplaceListingStatuses.Expired,
                MarketplaceListingStatuses.Archived
            },
            [MarketplaceListingStatuses.Reserved] = new[]
            {
                MarketplaceListingStatuses.Published,
                MarketplaceListingStatuses.Sold,
                MarketplaceListingStatuses.Archived
            }
        };

    private static readonly Expression<
        Func<MarketplaceListing, MarketplaceListingDto>>
        ListingProjection = listing => new MarketplaceListingDto
        {
            Id = listing.Id,
            ListingCode = listing.ListingCode,
            Title = listing.Title,
            WasteInventoryId = listing.WasteInventoryId,
            WasteTypeId = listing.WasteInventory.WasteTypeId,
            WasteTypeName = listing.WasteInventory.WasteType.Name,
            WasteCategoryName =
                listing.WasteInventory.WasteType.WasteCategory.Name,
            AvailableQuantity = listing.AvailableQuantity,
            UnitId = listing.WasteInventory.UnitId,
            UnitName = listing.WasteInventory.Unit.Name,
            UnitSymbol = listing.WasteInventory.Unit.Symbol,
            PricePerUnit = listing.PricePerUnit,
            MinimumOrderQuantity = listing.MinimumOrderQuantity,
            SellerIndustryId = listing.WasteInventory.Plant.IndustryId,
            SellerIndustryName =
                listing.WasteInventory.Plant.Industry.CompanyName,
            PlantId = listing.WasteInventory.PlantId,
            PlantName = listing.WasteInventory.Plant.Name,
            PlantAddress = listing.WasteInventory.Plant.Address,
            PublishDate = listing.PublishDate,
            ExpiryDate = listing.ExpiryDate,
            Status = listing.Status,
            IsPublished = listing.IsPublished
        };

    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="MarketplaceListingService"/> class.
    /// </summary>
    public MarketplaceListingService(
        ApplicationDbContext db,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider)
    {
        _db = db
            ?? throw new ArgumentNullException(nameof(db));

        _currentUserService = currentUserService
            ?? throw new ArgumentNullException(
                nameof(currentUserService));

        _dateTimeProvider = dateTimeProvider
            ?? throw new ArgumentNullException(
                nameof(dateTimeProvider));
    }

    /// <inheritdoc />
    public async Task<MarketplaceListingDto>
        CreateOwnedListingAsync(
            CreateMarketplaceListingDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        ValidateListingValues(
            dto.Title,
            dto.Description,
            dto.AvailableQuantity,
            dto.PricePerUnit,
            dto.MinimumOrderQuantity,
            dto.PublishDate,
            dto.ExpiryDate);

        var industryId = GetCurrentIndustryId();

        await EnsureActiveIndustryAsync(industryId);

        var inventory = await _db.WasteInventories
            .Include(x => x.Plant)
            .FirstOrDefaultAsync(x =>
                x.Id == dto.WasteInventoryId &&
                x.Plant.IndustryId == industryId &&
                !x.IsDeleted &&
                !x.Plant.IsDeleted)
            ?? throw new KeyNotFoundException(
                "Waste inventory was not found for the current industry.");

        if (dto.AvailableQuantity > inventory.AvailableQuantity)
        {
            throw new InvalidOperationException(
                "Listing quantity exceeds available inventory.");
        }

        if (dto.PublishImmediately && !inventory.Plant.IsVerified)
        {
            throw new InvalidOperationException(
                "The facility must be verified before its listing can be published.");
        }

        var currentTime = _dateTimeProvider.UtcNow;

        var listing = new MarketplaceListing
        {
            Id = Guid.NewGuid(),
            WasteInventoryId = inventory.Id,
            ListingCode = CreateListingCode(currentTime),
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            AvailableQuantity = dto.AvailableQuantity,
            ReservedQuantity = 0,
            PricePerUnit = dto.PricePerUnit,
            MinimumOrderQuantity = dto.MinimumOrderQuantity,
            PublishDate = dto.PublishDate,
            ExpiryDate = dto.ExpiryDate,
            Status = dto.PublishImmediately
                ? MarketplaceListingStatuses.Published
                : MarketplaceListingStatuses.Draft,
            IsPublished = dto.PublishImmediately,
            CreatedAt = currentTime,
            CreatedByUserId = _currentUserService.UserId,
            IsDeleted = false
        };

        await _db.MarketplaceListings.AddAsync(listing);
        await _db.SaveChangesAsync();

        return await GetListingSummaryAsync(listing.Id);
    }

    /// <inheritdoc />
    public async Task<MarketplaceListingDetailsDto>
        GetVisibleDetailsAsync(
            Guid listingId)
    {
        ValidateIdentifier(listingId);

        var industryId = GetCurrentIndustryId();

        var isOwner = await _db.MarketplaceListings
            .AsNoTracking()
            .AnyAsync(x =>
                x.Id == listingId &&
                x.WasteInventory.Plant.IndustryId == industryId &&
                !x.IsDeleted);

        var listing = await _db.MarketplaceListings
            .AsNoTracking()
            .Where(x =>
                x.Id == listingId &&
                !x.IsDeleted &&
                (isOwner ||
                 (x.IsPublished && x.Status == MarketplaceListingStatuses.Published)))
            .Select(x => new MarketplaceListingDetailsDto
            {
                Id = x.Id,
                ListingCode = x.ListingCode,
                Title = x.Title,
                Description = x.Description,
                WasteInventoryId = x.WasteInventoryId,
                WasteTypeId = x.WasteInventory.WasteTypeId,
                WasteTypeName = x.WasteInventory.WasteType.Name,
                WasteCategoryName =
                    x.WasteInventory.WasteType.WasteCategory.Name,
                AvailableQuantity = x.AvailableQuantity,
                ReservedQuantity = x.ReservedQuantity,
                UnitId = x.WasteInventory.UnitId,
                UnitName = x.WasteInventory.Unit.Name,
                UnitSymbol = x.WasteInventory.Unit.Symbol,
                PricePerUnit = x.PricePerUnit,
                MinimumOrderQuantity = x.MinimumOrderQuantity,
                SellerIndustryId =
                    x.WasteInventory.Plant.IndustryId,
                SellerIndustryName =
                    x.WasteInventory.Plant.Industry.CompanyName,
                PlantId = x.WasteInventory.PlantId,
                PlantName = x.WasteInventory.Plant.Name,
                PlantAddress = x.WasteInventory.Plant.Address,
                PublishDate = x.PublishDate,
                ExpiryDate = x.ExpiryDate,
                Status = x.Status,
                IsPublished = x.IsPublished,
                Classification = x.WasteInventory.Classification,
                InventoryDescription = x.WasteInventory.Description,
                StorageLocation = x.WasteInventory.StorageLocation,
                TotalViews = x.TotalViews,
                TotalInquiries = x.TotalInquiries,
                IsOwner = isOwner,
                MaterialPassport = x.WasteInventory.MaterialPassport == null
                    ? null
                    : new MaterialPassportDto
                    {
                        Id = x.WasteInventory.MaterialPassport.Id,
                        SourceProcess = x.WasteInventory.MaterialPassport.SourceProcess,
                        Composition = x.WasteInventory.MaterialPassport.Composition,
                        PurityPercentage = x.WasteInventory.MaterialPassport.PurityPercentage,
                        MoisturePercentage = x.WasteInventory.MaterialPassport.MoisturePercentage,
                        CarbonFootprint = x.WasteInventory.MaterialPassport.CarbonFootprint,
                        EnvironmentalImpact = x.WasteInventory.MaterialPassport.EnvironmentalImpact,
                        RecommendedUseCases = x.WasteInventory.MaterialPassport.RecommendedUseCases,
                        HandlingInstructions = x.WasteInventory.MaterialPassport.HandlingInstructions,
                        StorageRequirements = x.WasteInventory.MaterialPassport.StorageRequirements,
                        Remarks = x.WasteInventory.MaterialPassport.Remarks
                    }
            })
            .FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException(
                "Listing was not found or is not visible.");

        listing.Certificates = await _db.WasteCertificates
            .AsNoTracking()
            .Where(x =>
                x.WasteInventoryId == listing.WasteInventoryId &&
                !x.IsDeleted &&
                (isOwner || x.IsBuyerVisible))
            .Select(x => new WasteCertificateDto
            {
                Id = x.Id,
                CertificateName = x.CertificateName,
                CertificateNumber = x.CertificateNumber,
                CertificateType = x.CertificateType,
                LaboratoryName = x.LaboratoryName,
                IssueDate = x.IssueDate,
                ExpiryDate = x.ExpiryDate,
                FileUrl = $"/api/v1/waste/certificates/{x.Id}/download",
                FileType = x.FileType,
                Status = x.Status,
                IsBuyerVisible = x.IsBuyerVisible,
                Remarks = x.Remarks
            })
            .ToListAsync();

        return listing;
    }

    /// <inheritdoc />
    public async Task<MarketplaceListingDto>
        UpdateOwnedListingAsync(
            Guid listingId,
            UpdateMarketplaceListingDto dto)
    {
        ValidateIdentifier(listingId);
        ArgumentNullException.ThrowIfNull(dto);

        var industryId = GetCurrentIndustryId();

        await EnsureActiveIndustryAsync(industryId);

        var listing = await _db.MarketplaceListings
            .Include(x => x.WasteInventory)
            .ThenInclude(x => x.Plant)
            .FirstOrDefaultAsync(x =>
                x.Id == listingId &&
                x.WasteInventory.Plant.IndustryId == industryId &&
                !x.IsDeleted)
            ?? throw new KeyNotFoundException(
                "Listing was not found for the current industry.");

        if (await HasActiveTransactionAsync(listingId))
        {
            throw new InvalidOperationException(
                "A listing linked to an active transaction " +
                "cannot be edited.");
        }

        ValidateListingValues(
            dto.Title,
            dto.Description,
            dto.AvailableQuantity,
            dto.PricePerUnit,
            dto.MinimumOrderQuantity,
            listing.PublishDate,
            dto.ExpiryDate);

        if (dto.AvailableQuantity >
            listing.WasteInventory.AvailableQuantity)
        {
            throw new InvalidOperationException(
                "Listing quantity exceeds available inventory.");
        }

        listing.Title = dto.Title.Trim();
        listing.Description = dto.Description.Trim();
        listing.AvailableQuantity = dto.AvailableQuantity;
        listing.PricePerUnit = dto.PricePerUnit;
        listing.MinimumOrderQuantity = dto.MinimumOrderQuantity;
        listing.ExpiryDate = dto.ExpiryDate;
        listing.UpdatedAt = _dateTimeProvider.UtcNow;
        listing.UpdatedByUserId = _currentUserService.UserId;

        await _db.SaveChangesAsync();

        return await GetListingSummaryAsync(listingId);
    }

    /// <inheritdoc />
    public async Task<ListingStatusResultDto>
        ChangeOwnedStatusAsync(
            Guid listingId,
            ChangeMarketplaceListingStatusDto dto,
            CancellationToken cancellationToken = default)
    {
        ValidateIdentifier(listingId);
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.Status))
        {
            throw new ArgumentException(
                "Status is required.",
                nameof(dto.Status));
        }

        var industryId = GetCurrentIndustryId();

        var listing = await _db.MarketplaceListings
            .Include(x => x.WasteInventory)
            .ThenInclude(x => x.Plant)
            .FirstOrDefaultAsync(x =>
                x.Id == listingId &&
                x.WasteInventory.Plant.IndustryId == industryId &&
                !x.IsDeleted,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "Listing was not found for the current industry.");

        var targetStatus = dto.Status.Trim();

        if (targetStatus.Equals(
                MarketplaceListingStatuses.Published,
                StringComparison.OrdinalIgnoreCase) &&
            !listing.WasteInventory.Plant.IsVerified)
        {
            throw new InvalidOperationException(
                "The facility must be government verified before its listings can be published.");
        }

        if (!AllowedStatusTransitions.TryGetValue(
                listing.Status,
                out var allowedStatuses) ||
            !allowedStatuses.Contains(
                targetStatus,
                StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Status transition from {listing.Status} " +
                $"to {targetStatus} is not allowed.");
        }

        listing.Status = allowedStatuses.First(x =>
            x.Equals(
                targetStatus,
                StringComparison.OrdinalIgnoreCase));

        listing.IsPublished =
            listing.Status == MarketplaceListingStatuses.Published;
        listing.UpdatedAt = _dateTimeProvider.UtcNow;
        listing.UpdatedByUserId = _currentUserService.UserId;

        await _db.SaveChangesAsync(cancellationToken);

        return new ListingStatusResultDto
        {
            ListingId = listing.Id,
            Status = listing.Status,
            IsPublished = listing.IsPublished
        };
    }

    /// <inheritdoc />
    public async Task<MarketplaceListResponseDto>
        BrowseAsync(
            MarketplaceSearchDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateSearchRequest(request);

        var query = _db.MarketplaceListings
            .AsNoTracking()
            .Where(x =>
                !x.IsDeleted &&
                x.IsPublished &&
                x.Status == MarketplaceListingStatuses.Published &&
                x.WasteInventory.Plant.Industry.Status == "Active" &&
                x.WasteInventory.Plant.IsVerified &&
                !x.WasteInventory.IsDeleted);

        if (request.WasteTypeId.HasValue)
        {
            query = query.Where(x =>
                x.WasteInventory.WasteTypeId ==
                request.WasteTypeId.Value);
        }

        if (request.MinimumQuantity.HasValue)
        {
            query = query.Where(x =>
                x.AvailableQuantity >=
                request.MinimumQuantity.Value);
        }

        if (request.MaximumPrice.HasValue)
        {
            query = query.Where(x =>
                x.PricePerUnit <= request.MaximumPrice.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var searchPattern =
                $"%{request.SearchTerm.Trim()}%";

            query = query.Where(x =>
                EF.Functions.ILike(
                    x.Title,
                    searchPattern) ||
                EF.Functions.ILike(
                    x.Description,
                    searchPattern) ||
                EF.Functions.ILike(
                    x.WasteInventory.WasteType.Name,
                    searchPattern));
        }

        query = ApplySorting(query, request);

        var totalRecords = await query.CountAsync();

        var items = await query
            .Skip(
                (request.PageNumber - 1) *
                request.PageSize)
            .Take(request.PageSize)
            .Select(ListingProjection)
            .ToListAsync();

        return new MarketplaceListResponseDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords,
            TotalPages = totalRecords == 0
                ? 0
                : (int)Math.Ceiling(
                    totalRecords /
                    (double)request.PageSize)
        };
    }

    private async Task<MarketplaceListingDto>
        GetListingSummaryAsync(
            Guid listingId)
    {
        return await _db.MarketplaceListings
            .AsNoTracking()
            .Where(x => x.Id == listingId)
            .Select(ListingProjection)
            .SingleAsync();
    }

    private async Task EnsureActiveIndustryAsync(Guid industryId)
    {
        var industry = await _db.Industries
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.Id == industryId &&
                !item.IsDeleted);

        if (industry is null)
        {
            throw new KeyNotFoundException("Industry was not found.");
        }

        if (!industry.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The industry must be active before it can manage marketplace listings.");
        }
    }

    private async Task<bool> HasActiveTransactionAsync(
        Guid listingId)
    {
        return await _db.Transactions
            .AsNoTracking()
            .AnyAsync(x =>
                !x.IsDeleted &&
                x.ExchangeAgreement
                    .ExchangeProposal
                    .ExchangeMatch
                    .MarketplaceListingId == listingId &&
                x.Status != TransactionStatus.Completed &&
                x.Status != TransactionStatus.Cancelled);
    }

    private Guid GetCurrentIndustryId()
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedAccessException(
                "The current request is not authenticated.");
        }

        if (_currentUserService.IndustryId is not Guid industryId ||
            industryId == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "The current user is not associated with an industry.");
        }

        return industryId;
    }

    private static IQueryable<MarketplaceListing> ApplySorting(
        IQueryable<MarketplaceListing> query,
        MarketplaceSearchDto request)
    {
        return request.SortBy?.Trim().ToLowerInvariant() switch
        {
            "price" => request.SortDescending
                ? query.OrderByDescending(x => x.PricePerUnit)
                : query.OrderBy(x => x.PricePerUnit),

            "quantity" => request.SortDescending
                ? query.OrderByDescending(x => x.AvailableQuantity)
                : query.OrderBy(x => x.AvailableQuantity),

            _ => query
                .OrderByDescending(x => x.PublishDate)
                .ThenBy(x => x.ListingCode)
        };
    }

    private static string CreateListingCode(
        DateTime currentTime)
    {
        return
            $"LST-{currentTime:yyyyMMddHHmmssfff}-" +
            $"{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
    }

    private static void ValidateIdentifier(
        Guid listingId)
    {
        if (listingId == Guid.Empty)
        {
            throw new ArgumentException(
                "Listing identifier cannot be empty.",
                nameof(listingId));
        }
    }

    private static void ValidateSearchRequest(
        MarketplaceSearchDto request)
    {
        if (request.PageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageNumber),
                "Page number must be at least 1.");
        }

        if (request.PageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageSize),
                "Page size must be between 1 and 100.");
        }

        if (request.MinimumQuantity.HasValue &&
            request.MinimumQuantity.Value < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.MinimumQuantity),
                "Minimum quantity cannot be negative.");
        }

        if (request.MaximumPrice.HasValue &&
            request.MaximumPrice.Value < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.MaximumPrice),
                "Maximum price cannot be negative.");
        }
    }

    private static void ValidateListingValues(
        string? title,
        string? description,
        decimal availableQuantity,
        decimal pricePerUnit,
        decimal minimumOrderQuantity,
        DateOnly publishDate,
        DateOnly expiryDate)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException(
                "Title is required.",
                nameof(title));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException(
                "Description is required.",
                nameof(description));
        }

        if (availableQuantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(availableQuantity),
                "Available quantity must be greater than zero.");
        }

        if (pricePerUnit < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pricePerUnit),
                "Price per unit cannot be negative.");
        }

        if (minimumOrderQuantity <= 0 ||
            minimumOrderQuantity > availableQuantity)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumOrderQuantity),
                "Minimum order quantity must be greater than zero " +
                "and cannot exceed available quantity.");
        }

        if (expiryDate <= publishDate)
        {
            throw new ArgumentException(
                "Expiry date must follow publish date.",
                nameof(expiryDate));
        }
    }

    public async Task<MarketplaceListResponseDto> GetCurrentIndustryListingsAsync(
    MarketplaceSearchDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateSearchRequest(request);
        var industryId = GetCurrentIndustryId();
        var query = _db.MarketplaceListings.AsNoTracking().Where(x =>
            !x.IsDeleted && !x.WasteInventory.IsDeleted &&
            x.WasteInventory.Plant.IndustryId == industryId);
        if (request.WasteTypeId.HasValue)
            query = query.Where(x => x.WasteInventory.WasteTypeId == request.WasteTypeId.Value);
        if (request.MinimumQuantity.HasValue)
            query = query.Where(x => x.AvailableQuantity >= request.MinimumQuantity.Value);
        if (request.MaximumPrice.HasValue)
            query = query.Where(x => x.PricePerUnit <= request.MaximumPrice.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var pattern = $"%{request.SearchTerm.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Title, pattern) ||
                EF.Functions.ILike(x.Description, pattern) ||
                EF.Functions.ILike(x.ListingCode, pattern) ||
                EF.Functions.ILike(x.WasteInventory.WasteType.Name, pattern));
        }
        query = ApplySorting(query, request);
        var total = await query.CountAsync();
        var items = await query.Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize).Select(ListingProjection).ToListAsync();
        return new MarketplaceListResponseDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = total,
            TotalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)request.PageSize)
        };
    }

}
