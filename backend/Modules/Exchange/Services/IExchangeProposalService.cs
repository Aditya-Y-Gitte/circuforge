using backend.DTOs.Exchange;

namespace backend.Services.Exchange;

/// <summary>Defines proposal workflows for exchange participants.</summary>
public interface IExchangeProposalService
{
    Task<List<ExchangeProposalDto>> GetCurrentIndustryProposalsAsync();
    Task<ExchangeProposalDto> CreateAsync(
        Guid matchId,
        CreateExchangeProposalDto request);
    Task<ExchangeProposalDto> RespondAsync(
        Guid proposalId,
        UpdateExchangeProposalDto request);
}
