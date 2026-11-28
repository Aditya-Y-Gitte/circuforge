using backend.DTOs.Exchange;
using backend.Services.Exchange;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace backend.Controllers; [ApiController][Authorize][Route("api/exchange")] public class ExchangeController : ControllerBase { private readonly IExchangeMatchService _s; public ExchangeController(IExchangeMatchService s) => _s = s; [HttpGet("recommendations")] public async Task<ActionResult<List<ExchangeMatchDto>>> Recommendations([FromQuery] ExchangeRecommendationSearchDto q) => Ok(await _s.GetRecommendationsAsync(q)); [HttpPost("compatibility")] public async Task<ActionResult<CompatibilityResultDto>> Compatibility(CompatibilityRequestDto d) => Ok(await _s.AnalyzeCompatibilityAsync(d)); }