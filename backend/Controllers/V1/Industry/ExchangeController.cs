using backend.DTOs.Exchange;
using backend.Security;
using backend.Services.Exchange;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/exchange")]
public class ExchangeController : ControllerBase
{
    private readonly IExchangeMatchService _matchService;
    private readonly IExchangeProposalService _proposalService;
    private readonly IExchangeAgreementService _agreementService;

    public ExchangeController(
        IExchangeMatchService matchService,
        IExchangeProposalService proposalService,
        IExchangeAgreementService agreementService)
    {
        _matchService = matchService;
        _proposalService = proposalService;
        _agreementService = agreementService;
    }

    [HttpGet("recommendations")]
    public async Task<ActionResult<List<ExchangeMatchDto>>> Recommendations(
        [FromQuery] ExchangeRecommendationSearchDto query) =>
        Ok(await _matchService.GetRecommendationsAsync(query));

    [HttpPost("compatibility")]
    public async Task<ActionResult<CompatibilityResultDto>> Compatibility(
        CompatibilityRequestDto request) =>
        Ok(await _matchService.AnalyzeCompatibilityAsync(request));

    [HttpGet("proposals")]
    public async Task<ActionResult<List<ExchangeProposalDto>>> Proposals() =>
        Ok(await _proposalService.GetCurrentIndustryProposalsAsync());

    [HttpPost("matches/{matchId:guid}/proposals")]
    public async Task<ActionResult<ExchangeProposalDto>> CreateProposal(
        Guid matchId,
        CreateExchangeProposalDto request) =>
        Ok(await _proposalService.CreateAsync(matchId, request));

    [HttpPost("proposals/{proposalId:guid}/respond")]
    public async Task<ActionResult<ExchangeProposalDto>> RespondToProposal(
        Guid proposalId,
        UpdateExchangeProposalDto request) =>
        Ok(await _proposalService.RespondAsync(proposalId, request));

    [HttpPost("proposals/{proposalId:guid}/agreement")]
    public async Task<ActionResult<ExchangeAgreementDto>> CreateAgreement(
        Guid proposalId) =>
        Ok(await _agreementService.CreateFromAcceptedProposalAsync(proposalId));

    [HttpGet("agreements/{agreementId:guid}")]
    public async Task<ActionResult<ExchangeAgreementDto>> Agreement(
        Guid agreementId) =>
        Ok(await _agreementService.GetVisibleAsync(agreementId));
}
