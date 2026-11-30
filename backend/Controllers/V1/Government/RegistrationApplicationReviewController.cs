using backend.Modules.Registration.Contracts;
using backend.DTOs.Common;
using backend.Security;
using backend.Modules.Registration.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers.V1.Government;

/// <summary>
/// Provides the Government Officer workflow for reviewing pre-approval
/// registration applications.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentOfficer)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/government/registration-applications")]
public sealed class RegistrationApplicationReviewController : ControllerBase
{
    private readonly IRegistrationApplicationReviewService _service;

    public RegistrationApplicationReviewController(
        IRegistrationApplicationReviewService service) =>
        _service = service ?? throw new ArgumentNullException(nameof(service));

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RegistrationApplicationQueueItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RegistrationApplicationQueueItemDto>>>
        GetQueueAsync([FromQuery] PaginationRequestDto request) =>
            Ok(await _service.GetQueueAsync(request));

    [HttpGet("{applicationId:guid}")]
    [ProducesResponseType(typeof(RegistrationApplicationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RegistrationApplicationDetailDto>> GetDetailAsync(
        Guid applicationId) => Ok(await _service.GetDetailAsync(applicationId));

    [HttpPost("{applicationId:guid}/start-review")]
    [ProducesResponseType(typeof(RegistrationApplicationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationApplicationDetailDto>> StartReviewAsync(
        Guid applicationId) => Ok(await _service.StartReviewAsync(applicationId));

    [HttpPost("{applicationId:guid}/information-requests")]
    [ProducesResponseType(typeof(RegistrationApplicationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationApplicationDetailDto>>
        RequestInformationAsync(
            Guid applicationId,
            [FromBody] RequestRegistrationInformationDto request) =>
        Ok(await _service.RequestInformationAsync(applicationId, request));

    [HttpPost("{applicationId:guid}/approve")]
    [ProducesResponseType(typeof(RegistrationApplicationApprovalDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationApplicationApprovalDto>> ApproveAsync(
        Guid applicationId) => Ok(await _service.ApproveAsync(applicationId));

    [HttpPost("{applicationId:guid}/reject")]
    [ProducesResponseType(typeof(RegistrationApplicationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationApplicationDetailDto>> RejectAsync(
        Guid applicationId,
        [FromBody] RejectRegistrationApplicationDto request) =>
        Ok(await _service.RejectAsync(applicationId, request));

    [HttpGet("{applicationId:guid}/history")]
    [ProducesResponseType(typeof(IReadOnlyList<RegistrationApplicationHistoryItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<RegistrationApplicationHistoryItemDto>>>
        GetHistoryAsync(Guid applicationId) =>
        Ok(await _service.GetHistoryAsync(applicationId));
}
