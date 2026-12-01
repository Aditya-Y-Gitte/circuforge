using backend.DTOs.Compliance;
using backend.Security;
using backend.Services.Compliance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/compliance/certificates")]
public class ComplianceCertificatesController : ControllerBase
{
    private readonly IComplianceCertificateService _service;

    public ComplianceCertificatesController(IComplianceCertificateService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<ComplianceCertificateListResponseDto>> List(
        [FromQuery] ComplianceCertificateSearchDto request) =>
        Ok(await _service.GetCurrentIndustryCertificatesAsync(request));

    [HttpPost]
    public async Task<ActionResult<ComplianceCertificateDto>> Create(
        CreateComplianceCertificateDto dto)
    {
        var result = await _service.CreateAsync(dto);
        return Created($"/api/v1/compliance/certificates/{result.Id}", result);
    }

    [HttpPut("{certificateId:guid}")]
    public async Task<ActionResult<ComplianceCertificateDto>> Update(
        Guid certificateId,
        UpdateComplianceCertificateDto dto) =>
        Ok(await _service.UpdateAsync(certificateId, dto));
}
