using backend.Data;
using backend.DTOs.Exchange;
using backend.Models.Exchange;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Exchange;

/// <summary>Provides agreement operations scoped to exchange participants.</summary>
public sealed class ExchangeAgreementService : IExchangeAgreementService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ExchangeAgreementService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<ExchangeAgreementDto> CreateFromAcceptedProposalAsync(
        Guid proposalId)
    {
        if (proposalId == Guid.Empty)
            throw new ArgumentException(
                "Proposal identifier is required.",
                nameof(proposalId));
        var industryId = CurrentIndustryId();
        var proposal = await _db.ExchangeProposals
            .Include(item => item.Agreement)
            .FirstOrDefaultAsync(item =>
                item.Id == proposalId &&
                !item.IsDeleted &&
                (item.SellerIndustryId == industryId ||
                 item.BuyerIndustryId == industryId))
            ?? throw new KeyNotFoundException(
                "Proposal was not found for the current industry.");
        if (proposal.Status != "Accepted")
            throw new InvalidOperationException(
                "An agreement can only be created from an accepted proposal.");
        await EnsureActiveIndustriesAsync(
            proposal.SellerIndustryId,
            proposal.BuyerIndustryId);
        if (proposal.Agreement is not null)
            throw new InvalidOperationException(
                "An agreement already exists for this proposal.");
        if (proposal.ExpiryDate < DateOnly.FromDateTime(_clock.UtcNow))
            throw new InvalidOperationException(
                "The accepted proposal has expired.");
        if (proposal.ProposedDeliveryDate < DateOnly.FromDateTime(_clock.UtcNow))
            throw new InvalidOperationException(
                "The proposed delivery date has passed.");

        var now = _clock.UtcNow;
        var agreement = new ExchangeAgreement
        {
            Id = Guid.NewGuid(),
            ExchangeProposalId = proposal.Id,
            AgreementNumber = CreateAgreementNumber(now),
            EffectiveDate = DateOnly.FromDateTime(now),
            ExpiryDate = proposal.ExpiryDate,
            ApprovedQuantity = proposal.ProposedQuantity,
            ApprovedPricePerUnit = proposal.ProposedPricePerUnit,
            ContractValue = proposal.ProposedTotalAmount,
            Status = "Active",
            Remarks = proposal.Notes,
            CreatedAt = now,
            CreatedByUserId = _currentUser.UserId,
            IsDeleted = false
        };
        await _db.ExchangeAgreements.AddAsync(agreement);
        await _db.SaveChangesAsync();
        return Map(agreement);
    }

    public async Task<ExchangeAgreementDto> GetVisibleAsync(Guid agreementId)
    {
        if (agreementId == Guid.Empty)
            throw new ArgumentException(
                "Agreement identifier is required.",
                nameof(agreementId));
        var industryId = CurrentIndustryId();
        return await _db.ExchangeAgreements.AsNoTracking()
            .Where(agreement =>
                agreement.Id == agreementId &&
                !agreement.IsDeleted &&
                !agreement.ExchangeProposal.IsDeleted &&
                (agreement.ExchangeProposal.SellerIndustryId == industryId ||
                 agreement.ExchangeProposal.BuyerIndustryId == industryId))
            .Select(agreement => new ExchangeAgreementDto
            {
                Id = agreement.Id,
                ExchangeProposalId = agreement.ExchangeProposalId,
                AgreementNumber = agreement.AgreementNumber,
                EffectiveDate = agreement.EffectiveDate,
                ExpiryDate = agreement.ExpiryDate,
                ApprovedQuantity = agreement.ApprovedQuantity,
                ApprovedPricePerUnit = agreement.ApprovedPricePerUnit,
                ContractValue = agreement.ContractValue,
                Status = agreement.Status,
                Remarks = agreement.Remarks
            })
            .FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException(
                "Agreement was not found for the current industry.");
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
                "The seller and buyer industries must be active before an agreement can begin.");
        }

        if (industries.Count != 2)
        {
            throw new KeyNotFoundException("A participating industry was not found.");
        }
    }

    private Guid CurrentIndustryId() =>
        _currentUser.IsAuthenticated &&
        _currentUser.IndustryId is Guid id &&
        id != Guid.Empty
            ? id
            : throw new UnauthorizedAccessException(
                "Current user is not associated with an industry.");

    private static string CreateAgreementNumber(DateTime now) =>
        $"AGR-{now:yyyyMMddHHmmssfff}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    private static ExchangeAgreementDto Map(ExchangeAgreement agreement) => new()
    {
        Id = agreement.Id,
        ExchangeProposalId = agreement.ExchangeProposalId,
        AgreementNumber = agreement.AgreementNumber,
        EffectiveDate = agreement.EffectiveDate,
        ExpiryDate = agreement.ExpiryDate,
        ApprovedQuantity = agreement.ApprovedQuantity,
        ApprovedPricePerUnit = agreement.ApprovedPricePerUnit,
        ContractValue = agreement.ContractValue,
        Status = agreement.Status,
        Remarks = agreement.Remarks
    };
}
