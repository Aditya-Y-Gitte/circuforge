using backend.DTOs.Reports;
using backend.Security;
using backend.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/industry/reports")]
public class IndustryReportsController : ControllerBase
{
    private readonly IIndustryReportService _service;

    public IndustryReportsController(IIndustryReportService service) => _service = service;

    [HttpPost]
    public async Task<ActionResult<IndustryReportDto>> Generate(
        GenerateIndustryReportDto request) =>
        Ok(await _service.GenerateAsync(request));
}
