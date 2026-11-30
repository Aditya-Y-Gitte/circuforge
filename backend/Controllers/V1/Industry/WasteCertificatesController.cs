using backend.DTOs.WasteCertificates;
using backend.Security;
using backend.Services.Waste;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/waste")]
public sealed class WasteCertificatesController : ControllerBase
{
    private readonly IWasteCertificateService _service;

    public WasteCertificatesController(IWasteCertificateService service) =>
        _service = service ?? throw new ArgumentNullException(nameof(service));

    [HttpPost("inventories/{inventoryId:guid}/certificates")]
    [Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<WasteCertificateDto>> Upload(
        Guid inventoryId,
        [FromForm] UploadWasteCertificateDto request,
        CancellationToken cancellationToken)
    {
        var certificate = await _service.UploadForCurrentIndustryAsync(
            inventoryId,
            request,
            cancellationToken);
        return CreatedAtAction(
            nameof(Download),
            new { certificateId = certificate.Id },
            certificate);
    }

    [HttpGet("certificates/{certificateId:guid}/download")]
    public async Task<IActionResult> Download(
        Guid certificateId,
        CancellationToken cancellationToken)
    {
        var file = await _service.OpenVisibleAsync(
            certificateId,
            cancellationToken);
        return File(file.Content, file.ContentType, file.DownloadFileName);
    }
}
