using backend.Modules.Registration.Contracts;
using backend.Security;
using backend.Modules.Registration.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers.V1.Government;

/// <summary>Government Officer review operations for application documents.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentOfficer)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/government/registration-applications/{applicationId:guid}/documents")]
public sealed class RegistrationApplicationDocumentReviewController : ControllerBase
{
    private readonly IRegistrationApplicationDocumentService _service;

    public RegistrationApplicationDocumentReviewController(
        IRegistrationApplicationDocumentService service) =>
        _service = service ?? throw new ArgumentNullException(nameof(service));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RegistrationApplicationDocumentDto>>>
        ListAsync(Guid applicationId, CancellationToken cancellationToken) =>
        Ok(await _service.GetForReviewAsync(applicationId, cancellationToken));

    [HttpGet("{documentId:guid}/download")]
    public async Task<IActionResult> DownloadAsync(
        Guid applicationId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var document = await _service.OpenForReviewAsync(
            applicationId,
            documentId,
            cancellationToken);
        return File(document.Content, document.ContentType, document.DownloadFileName);
    }

    [HttpPost("{documentId:guid}/review")]
    public async Task<ActionResult<RegistrationApplicationDocumentDto>> ReviewAsync(
        Guid applicationId,
        Guid documentId,
        [FromBody] ReviewRegistrationApplicationDocumentDto request,
        CancellationToken cancellationToken) =>
        Ok(await _service.ReviewAsync(
            applicationId,
            documentId,
            request,
            cancellationToken));
}
