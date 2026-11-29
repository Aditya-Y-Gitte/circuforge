using backend.Data;
using backend.DTOs.Exchange;
using backend.Models.Exchange;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Exchange;

/// <summary>Provides proposal workflows scoped to the current industry.</summary>
public sealed class ExchangeProposalService : IExchangeProposalService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ExchangeProposalService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<List<ExchangeProposalDto>> GetCurrentIndustryProposalsAsync()
    {
        var industryId = CurrentIndustryId();
        return await _db.ExchangeProposals.AsNoTracking()
            .Where(proposal =>
                !proposal.IsDeleted &&
                (proposal.SellerIndustryId == industryId ||
                 proposal.BuyerIndustryId == industryId))
            .OrderByDescending(proposal => proposal.CreatedAt)
            .Select(proposal => new ExchangeProposalDto
            {
                Id = proposal.Id,
                ExchangeMatchId = proposal.ExchangeMatchId,
                SellerIndustryId = proposal.SellerIndustryId,
                SellerIndustryName = proposal.SellerIndustry.CompanyName,
                BuyerIndustryId = proposal.BuyerIndustryId,
                BuyerIndustryName = proposal.BuyerIndustry.CompanyName,
                ProposedQuantity = proposal.ProposedQuantity,
                ProposedPricePerUnit = proposal.ProposedPricePerUnit,
                ProposedTotalAmount = proposal.ProposedTotalAmount,
                ProposedDeliveryDate = proposal.ProposedDeliveryDate,
                PaymentTerms = proposal.PaymentTerms,
                TransportResponsibility = proposal.TransportResponsibility,
                Notes = proposal.Notes,
                Status = proposal.Status,
                ExpiryDate = proposal.ExpiryDate,
                AgreementId = proposal.Agreement == null ? null : proposal.Agreement.Id,
                CurrentUserParty = proposal.SellerIndustryId == industryId
                    ? "Seller"
                    : "Buyer"
            })
            .ToListAsync();
    }

    public async Task<ExchangeProposalDto> CreateAsync(
        Guid matchId,
        CreateExchangeProposalDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(
            matchId,
            request,
            DateOnly.FromDateTime(_clock.UtcNow));
        var industryId = CurrentIndustryId();
        var match = await _db.ExchangeMatches
            .Include(item => item.MarketplaceListing)
                .ThenInclude(listing => listing.WasteInventory)
                    .ThenInclude(inventory => inventory.Plant)
            .FirstOrDefaultAsync(item =>
                item.Id == matchId &&
                !item.IsDeleted &&
                item.Status != "Rejected" &&
                item.Status != "Expired" &&
                item.MarketplaceListing.IsPublished &&
                item.MarketplaceListing.Status == "Published" &&
                !item.MarketplaceListing.IsDeleted &&
                !item.MarketplaceListing.WasteInventory.IsDeleted &&
                !item.MarketplaceListing.WasteInventory.Plant.IsDeleted &&
                item.MarketplaceListing.WasteInventory.Plant.IsVerified)
            ?? throw new KeyNotFoundException(
                "Active exchange match was not found.");

        var sellerIndustryId = match.MarketplaceListing.WasteInventory.Plant.IndustryId;
        var buyerIndustryId = match.TargetIndustryId;
        if (industryId != sellerIndustryId && industryId != buyerIndustryId)
            throw new KeyNotFoundException(
                "Exchange match was not found for the current industry.");
        await EnsureActiveIndustriesAsync(sellerIndustryId, buyerIndustryId);
        if (sellerIndustryId == buyerIndustryId)
            throw new InvalidOperationException(
                "An industry cannot propose an exchange with itself.");
        var availableQuantity = Math.Min(
            match.MarketplaceListing.AvailableQuantity -
            match.MarketplaceListing.ReservedQuantity,
            match.MarketplaceListing.WasteInventory.AvailableQuantity);
        if (request.ProposedQuantity > availableQuantity)
        {
            throw new InvalidOperationException(
                "Proposed quantity exceeds the listing's available quantity.");
        }

        var now = _clock.UtcNow;
        var proposal = new ExchangeProposal
        {
            Id = Guid.NewGuid(),
            ExchangeMatchId = match.Id,
            SellerIndustryId = sellerIndustryId,
            BuyerIndustryId = buyerIndustryId,
            ProposedQuantity = request.ProposedQuantity,
            ProposedPricePerUnit = request.ProposedPricePerUnit,
            ProposedTotalAmount = request.ProposedQuantity * request.ProposedPricePerUnit,
            ProposedDeliveryDate = request.ProposedDeliveryDate,
            PaymentTerms = request.PaymentTerms.Trim(),
            TransportResponsibility = request.TransportResponsibility.Trim(),
            Notes = Optional(request.Notes),
            Status = "Pending",
            ExpiryDate = request.ExpiryDate,
            CreatedAt = now,
            CreatedByUserId = _currentUser.UserId,
            IsDeleted = false
        };
        match.Status = "Proposed";
        match.UpdatedAt = now;
        match.UpdatedByUserId = _currentUser.UserId;

        await _db.ExchangeProposals.AddAsync(proposal);
        await _db.SaveChangesAsync();
        return await GetProposalAsync(proposal.Id, industryId);
    }

    public async Task<ExchangeProposalDto> RespondAsync(
        Guid proposalId,
        UpdateExchangeProposalDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (proposalId == Guid.Empty)
            throw new ArgumentException(
                "Proposal identifier is required.",
                nameof(proposalId));
        var industryId = CurrentIndustryId();
        var proposal = await _db.ExchangeProposals.FirstOrDefaultAsync(item =>
            item.Id == proposalId &&
            !item.IsDeleted &&
            (item.SellerIndustryId == industryId ||
             item.BuyerIndustryId == industryId))
            ?? throw new KeyNotFoundException(
                "Proposal was not found for the current industry.");
        await EnsureActiveIndustriesAsync(
            proposal.SellerIndustryId,
            proposal.BuyerIndustryId);

        if (proposal.Status != "Pending")
            throw new InvalidOperationException(
                "Only pending proposals can be updated.");
        if (proposal.ExpiryDate < DateOnly.FromDateTime(_clock.UtcNow))
            throw new InvalidOperationException("The proposal has expired.");
        if (string.IsNullOrWhiteSpace(request.Action))
            throw new ArgumentException("Action is required.", nameof(request.Action));

        var action = request.Action.Trim();
        if (action.Equals("Withdraw", StringComparison.OrdinalIgnoreCase))
        {
            if (proposal.CreatedByUserId != _currentUser.UserId)
                throw new UnauthorizedAccessException(
                    "Only the proposal creator can withdraw it.");
            proposal.Status = "Withdrawn";
        }
        else if (action.Equals("Accept", StringComparison.OrdinalIgnoreCase) ||
                 action.Equals("Reject", StringComparison.OrdinalIgnoreCase))
        {
            var creatorIndustryId = await _db.Users
                .Where(user => user.Id == proposal.CreatedByUserId)
                .Select(user => user.IndustryId)
                .FirstOrDefaultAsync();
            if (creatorIndustryId is null)
                throw new InvalidOperationException(
                    "The proposal creator is no longer associated with an industry.");
            if (creatorIndustryId == industryId)
                throw new InvalidOperationException(
                    "Only the other industry can accept or reject this proposal.");
            proposal.Status = action.Equals("Accept", StringComparison.OrdinalIgnoreCase)
                ? "Accepted"
                : "Rejected";
        }
        else
        {
            throw new ArgumentException(
                "Action must be Accept, Reject, or Withdraw.",
                nameof(request.Action));
        }

        proposal.Notes = MergeNotes(proposal.Notes, request.Notes);
        proposal.UpdatedAt = _clock.UtcNow;
        proposal.UpdatedByUserId = _currentUser.UserId;
        await _db.SaveChangesAsync();
        return await GetProposalAsync(proposal.Id, industryId);
    }

    private async Task EnsureActiveIndustriesAsync(
        Guid sellerIndustryId,
        Guid buyerIndustryId)
    {
        var industries = await _db.Industries
            .AsNoTracking()
            .Where(item =>
                (item.Id == sellerIndustryId || item.Id == buyerIndustryId) &&
                !item.IsDeleted)
            .Select(item => new { item.Id, item.Status })
            .ToListAsync();

        if (industries.Any(item =>
            !item.Status.Equals("Active", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "The seller and buyer industries must be active before exchanges can begin.");
        }

        if (industries.Count != 2)
        {
            throw new KeyNotFoundException("A participating industry was not found.");
        }
    }

    private async Task<ExchangeProposalDto> GetProposalAsync(
        Guid proposalId,
        Guid industryId) =>
        await _db.ExchangeProposals.AsNoTracking()
            .Where(proposal =>
                proposal.Id == proposalId &&
                !proposal.IsDeleted &&
                (proposal.SellerIndustryId == industryId ||
                 proposal.BuyerIndustryId == industryId))
            .Select(proposal => new ExchangeProposalDto
            {
                Id = proposal.Id,
                ExchangeMatchId = proposal.ExchangeMatchId,
                SellerIndustryId = proposal.SellerIndustryId,
                SellerIndustryName = proposal.SellerIndustry.CompanyName,
                BuyerIndustryId = proposal.BuyerIndustryId,
                BuyerIndustryName = proposal.BuyerIndustry.CompanyName,
                ProposedQuantity = proposal.ProposedQuantity,
                ProposedPricePerUnit = proposal.ProposedPricePerUnit,
                ProposedTotalAmount = proposal.ProposedTotalAmount,
                ProposedDeliveryDate = proposal.ProposedDeliveryDate,
                PaymentTerms = proposal.PaymentTerms,
                TransportResponsibility = proposal.TransportResponsibility,
                Notes = proposal.Notes,
                Status = proposal.Status,
                ExpiryDate = proposal.ExpiryDate,
                AgreementId = proposal.Agreement == null ? null : proposal.Agreement.Id,
                CurrentUserParty = proposal.SellerIndustryId == industryId
                    ? "Seller"
                    : "Buyer"
            })
            .FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException("Proposal was not found.");

    private Guid CurrentIndustryId() =>
        _currentUser.IsAuthenticated &&
        _currentUser.IndustryId is Guid id &&
        id != Guid.Empty
            ? id
            : throw new UnauthorizedAccessException(
                "Current user is not associated with an industry.");

    private static void ValidateRequest(
        Guid matchId,
        CreateExchangeProposalDto request,
        DateOnly today)
    {
        if (matchId == Guid.Empty)
            throw new ArgumentException("Match identifier is required.", nameof(matchId));
        if (request.ProposedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(request.ProposedQuantity));
        if (request.ProposedPricePerUnit <= 0)
            throw new ArgumentOutOfRangeException(nameof(request.ProposedPricePerUnit));
        Require(request.PaymentTerms, nameof(request.PaymentTerms));
        Require(request.TransportResponsibility, nameof(request.TransportResponsibility));
        if (request.ProposedDeliveryDate < today)
            throw new ArgumentException("Delivery date cannot be in the past.", nameof(request.ProposedDeliveryDate));
        if (request.ExpiryDate < today)
        {
            throw new ArgumentException(
                "Expiry date cannot be in the past.",
                nameof(request.ExpiryDate));
        }
    }

    private static void Require(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} is required.", name);
    }

    private static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? MergeNotes(string? existing, string? added) =>
        string.IsNullOrWhiteSpace(added)
            ? existing
            : string.IsNullOrWhiteSpace(existing)
                ? added.Trim()
                : $"{existing}\n{added.Trim()}";
}
