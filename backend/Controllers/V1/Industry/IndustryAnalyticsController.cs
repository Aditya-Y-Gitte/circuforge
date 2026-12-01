using backend.DTOs.Analytics;
using backend.Security;
using backend.Services.Analytics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/industry/analytics")]
public class IndustryAnalyticsController : ControllerBase
{
    private readonly IIndustryAnalyticsService _service;

    public IndustryAnalyticsController(IIndustryAnalyticsService service) => _service = service;

    [HttpGet("dashboard")]
    public async Task<ActionResult<IndustryDashboardAnalyticsDto>> Dashboard(
        [FromQuery] AnalyticsPeriodDto period) =>
        Ok(await _service.GetDashboardAsync(period));

    [HttpGet("waste")]
    public async Task<ActionResult<IndustryWasteAnalyticsDto>> Waste(
        [FromQuery] AnalyticsPeriodDto period) =>
        Ok(await _service.GetWasteAnalyticsAsync(period));

    [HttpGet("transactions")]
    public async Task<ActionResult<IndustryTransactionAnalyticsDto>> Transactions(
        [FromQuery] AnalyticsPeriodDto period) =>
        Ok(await _service.GetTransactionAnalyticsAsync(period));

    [HttpGet("sustainability")]
    public async Task<ActionResult<IndustrySustainabilityAnalyticsDto>> Sustainability(
        [FromQuery] AnalyticsPeriodDto period) =>
        Ok(await _service.GetSustainabilityAnalyticsAsync(period));
}
