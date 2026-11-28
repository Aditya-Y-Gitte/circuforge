using backend.DTOs.Exchange;
using backend.Security;
using backend.Services.Exchange;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
[Route("api/exchange")]
public class ExchangeController : ControllerBase
{
    private readonly IExchangeMatchService _service;

    public ExchangeController(IExchangeMatchService service) =>
        _service = service;

    [HttpGet("recommendations")]
    public async Task<ActionResult<List<ExchangeMatchDto>>> Recommendations(
        [FromQuery] ExchangeRecommendationSearchDto query) =>
        Ok(await _service.GetRecommendationsAsync(query));

    [HttpPost("compatibility")]
    public async Task<ActionResult<CompatibilityResultDto>> Compatibility(
        CompatibilityRequestDto request) =>
        Ok(await _service.AnalyzeCompatibilityAsync(request));
}
