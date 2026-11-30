using backend.DTOs.IndustryDocuments;
using backend.Security;
using backend.Services.Industries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

/// <summary>Exposes secure document operations for the authenticated industry.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/industry/documents")]
public class IndustryDocumentsController : ControllerBase
{
    private readonly IIndustryDocumentService _service;
    public IndustryDocumentsController(IIndustryDocumentService service) =>
        _service = service ?? throw new ArgumentNullException(nameof(service));

    [HttpGet]
    public async Task<ActionResult<List<IndustryDocumentDto>>> List() =>
        Ok(await _service.GetCurrentIndustryDocumentsAsync());

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<IndustryDocumentDto>> Upload(
        [FromForm] UploadIndustryDocumentDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _service.UploadForCurrentIndustryAsync(
            dto,
            cancellationToken);
        return Created($"/api/v1/industry/documents/{result.Id}", result);
    }

    [HttpGet("{documentId:guid}/download")]
    public async Task<IActionResult> Download(
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var file = await _service.OpenCurrentIndustryDocumentAsync(
            documentId,
            cancellationToken);
        return File(file.Content, file.ContentType, file.DownloadFileName);
    }

    [HttpDelete("{documentId:guid}")]
    public async Task<IActionResult> Delete(
        Guid documentId,
        CancellationToken cancellationToken)
    {
        await _service.DeleteForCurrentIndustryAsync(documentId, cancellationToken);
        return NoContent();
    }
}
