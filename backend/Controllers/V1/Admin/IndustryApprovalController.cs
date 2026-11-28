using backend.Services.Admin;
using backend.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using backend.DTOs.Admin.IndustryApproval;

namespace backend.Controllers.V1.Admin;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentOfficer)]
[Route("api/v1/admin/industries")]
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
    public async Task<IActionResult>
    ApproveIndustry(
        Guid industryId)
    {
        await _service
            .ApproveIndustryAsync(
                industryId);

        return Ok(new
        {
            Message =
                "Industry approved successfully"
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
