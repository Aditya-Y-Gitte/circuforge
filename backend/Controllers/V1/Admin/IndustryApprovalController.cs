using backend.Services.Admin;
using backend.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using backend.DTOs.Admin.IndustryApproval;

namespace backend.Controllers.V1.Admin;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentOfficer)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/industries")]
public class IndustryApprovalController
    : ControllerBase
{
    private readonly
        IIndustryApprovalService _service;

    public IndustryApprovalController(
        IIndustryApprovalService service)
    {
        _service = service;
    }

    [HttpGet("pending")]
    public async Task<IActionResult>
        GetPendingIndustries()
    {
        var result =
            await _service
                .GetPendingIndustriesAsync();

        return Ok(result);
    }

    [HttpGet("{industryId}")]
    public async Task<IActionResult>
GetIndustryDetails(
    Guid industryId)
    {
        var result =
            await _service
                .GetIndustryDetailsAsync(
                    industryId);

        return Ok(result);
    }

    [HttpPost("{industryId}/approve")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status410Gone)]
    public IActionResult ApproveIndustry(Guid industryId)
    {
        return StatusCode(StatusCodes.Status410Gone, new ProblemDetails
        {
            Status = StatusCodes.Status410Gone,
            Title = "Direct industry approval has been retired.",
            Detail = "Approve the registration application through the government registration-application workflow."
        });
    }

    [HttpPost("{industryId}/reject")]
    public async Task<IActionResult>
    RejectIndustry(
        Guid industryId,
        [FromBody]
    RejectIndustryRequest request)
    {
        await _service
            .RejectIndustryAsync(
                industryId,
                request.Reason);

        return Ok(new
        {
            Message =
                "Industry rejected successfully"
        });
    }

}
