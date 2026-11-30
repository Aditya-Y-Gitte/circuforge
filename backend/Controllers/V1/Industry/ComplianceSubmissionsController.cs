using backend.DTOs.Compliance;
using backend.Security;
using backend.Services.Compliance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/compliance/submissions")]
public class ComplianceSubmissionsController : ControllerBase
{
    private readonly IComplianceSubmissionService _service;

    public ComplianceSubmissionsController(IComplianceSubmissionService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<ComplianceSubmissionListResponseDto>> List(
        [FromQuery] ComplianceSubmissionSearchDto request) =>
        Ok(await _service.GetCurrentIndustrySubmissionsAsync(request));

    [HttpPost]
    public async Task<ActionResult<ComplianceSubmissionDto>> Create(
        CreateComplianceSubmissionDto dto)
    {
        var result = await _service.CreateAsync(dto);
        return Created($"/api/v1/compliance/submissions/{result.Id}", result);
    }

    [HttpGet("{submissionId:guid}")]
    public async Task<ActionResult<ComplianceSubmissionDetailsDto>> Details(
        Guid submissionId) =>
        Ok(await _service.GetDetailsAsync(submissionId));

    [HttpPut("{submissionId:guid}")]
    public async Task<ActionResult<ComplianceSubmissionDto>> Update(
        Guid submissionId,
        UpdateComplianceSubmissionDto dto) =>
        Ok(await _service.UpdateAsync(submissionId, dto));

    [HttpPost("{submissionId:guid}/submit")]
    public async Task<ActionResult<ComplianceSubmissionDto>> Submit(
        Guid submissionId,
        SubmitComplianceSubmissionDto dto) =>
        Ok(await _service.SubmitAsync(submissionId, dto));
}
