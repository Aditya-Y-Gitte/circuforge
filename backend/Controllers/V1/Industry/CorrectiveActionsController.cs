using backend.DTOs.Compliance;
using backend.Security;
using backend.Services.Compliance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/compliance/corrective-actions")]
public class CorrectiveActionsController : ControllerBase
{
    private readonly ICorrectiveActionService _service;

    public CorrectiveActionsController(ICorrectiveActionService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<CorrectiveActionListResponseDto>> List(
        [FromQuery] CorrectiveActionSearchDto request) =>
        Ok(await _service.GetCurrentIndustryActionsAsync(request));

    [HttpPut("{actionId:guid}")]
    public async Task<ActionResult<CorrectiveActionDto>> Update(
        Guid actionId,
        UpdateCorrectiveActionDto dto) =>
        Ok(await _service.UpdateAsync(actionId, dto));

    [HttpPost("{actionId:guid}/submit-resolution")]
    public async Task<ActionResult<CorrectiveActionDto>> Submit(
        Guid actionId,
        SubmitCorrectiveActionResolutionDto dto) =>
        Ok(await _service.SubmitResolutionAsync(actionId, dto));
}
