
using backend.DTOs.Government.Compliance;
using backend.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using backend.Services.Government;
using backend.Controllers.Government;

/// <summary>
/// Provides compliance analytics, review management,
/// and compliance notice operations for government users.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/government/compliance")]
public class GovernmentComplianceController : ControllerBase
{
    private readonly IComplianceService _service;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="GovernmentComplianceController"/>.
    /// </summary>
    /// <param name="service">
    /// Compliance service dependency.
    /// </param>
    public GovernmentComplianceController(
        IComplianceService service)
    {
        _service = service
            ?? throw new ArgumentNullException(nameof(service));
    }

    /// <summary>
    /// Retrieves compliance dashboard information.
    /// </summary>
    /// <returns>
    /// Compliance analytics dashboard.
    /// </returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get()
    {
        var result =
            await _service.GetComplianceDashboardAsync();

        return Ok(result);
    }

    /// <summary>
    /// Saves compliance review remarks for an industry.
    /// </summary>
    /// <param name="request">
    /// Review request information.
    /// </param>
    /// <returns>
    /// Success response.
    /// </returns>
    [HttpPost("review")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SaveReview(
        [FromBody] ComplianceReviewRequestDto request)
    {
        if (request is null)
        {
            return BadRequest(
                "Request body cannot be null.");
        }

        if (request.ComplianceSubmissionId == Guid.Empty)
        {
            return BadRequest(
                "Compliance submission Id is required.");
        }

        if (string.IsNullOrWhiteSpace(
                request.AuthorityRemarks))
        {
            return BadRequest(
                "Authority remarks are required.");
        }

        await _service.SaveReviewAsync(request);

        return Ok(new
        {
            Message = "Compliance review saved successfully."
        });
    }

    /// <summary>
    /// Sends a compliance notice to an industry.
    /// </summary>
    /// <param name="request">
    /// Compliance notice details.
    /// </param>
    /// <returns>
    /// Success response.
    /// </returns>
    [HttpPost("notice")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendNotice(
        [FromBody] SendComplianceNoticeRequestDto request)
    {
        if (request is null)
        {
            return BadRequest(
                "Request body cannot be null.");
        }

        if (request.IndustryId == Guid.Empty)
        {
            return BadRequest(
                "Industry Id is required.");
        }

        if (string.IsNullOrWhiteSpace(
                request.NoticeMessage))
        {
            return BadRequest(
                "Notice message is required.");
        }

        await _service.SendNoticeAsync(request);

        return Ok(new
        {
            Message = "Compliance notice sent successfully."
        });
    }
}
