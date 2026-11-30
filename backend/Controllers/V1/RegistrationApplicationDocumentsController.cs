using backend.DTOs.Industry;
using backend.Modules.Registration.Contracts;
using backend.Modules.Registration.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace backend.Controllers.V1;

/// <summary>
/// Applicant document operations protected by a tracking secret supplied in
/// the request body or multipart form, never in a URL.
/// </summary>
[ApiController]
[AllowAnonymous]
[EnableRateLimiting("RegistrationTracking")]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/registrations/documents")]
public sealed class RegistrationApplicationDocumentsController : ControllerBase
{
    private readonly IRegistrationApplicationDocumentService _service;

    public RegistrationApplicationDocumentsController(
        IRegistrationApplicationDocumentService service) =>
        _service = service ?? throw new ArgumentNullException(nameof(service));

    [HttpPost("list")]
    public async Task<ActionResult<IReadOnlyList<RegistrationApplicationDocumentDto>>>
        ListAsync([FromBody] RegistrationTrackingRequestDto credentials,
            CancellationToken cancellationToken) =>
        Ok(await _service.GetForApplicantAsync(credentials, cancellationToken));

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<RegistrationApplicationDocumentDto>> UploadAsync(
        [FromForm] UploadRegistrationApplicationDocumentDto request,
        CancellationToken cancellationToken)
    {
        var document = await _service.UploadAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, document);
    }

    [HttpPost("{documentId:guid}/replacement")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<RegistrationApplicationDocumentDto>> ReplaceAsync(
        Guid documentId,
        [FromForm] UploadRegistrationApplicationDocumentDto request,
        CancellationToken cancellationToken) =>
        Ok(await _service.ReplaceAsync(documentId, request, cancellationToken));

    [HttpPost("{documentId:guid}/download")]
    public async Task<IActionResult> DownloadAsync(
        Guid documentId,
        [FromBody] RegistrationTrackingRequestDto credentials,
        CancellationToken cancellationToken)
    {
        var document = await _service.OpenForApplicantAsync(
            documentId,
            credentials,
            cancellationToken);
        return File(document.Content, document.ContentType, document.DownloadFileName);
    }
}
