using backend.DTOs.Exchange;

namespace backend.Services.Exchange;

/// <summary>Defines agreement creation and retrieval for exchange participants.</summary>
public interface IExchangeAgreementService
{
    Task<ExchangeAgreementDto> CreateFromAcceptedProposalAsync(Guid proposalId);
    Task<ExchangeAgreementDto> GetVisibleAsync(Guid agreementId);
}
