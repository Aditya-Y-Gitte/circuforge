using backend.DTOs.Common;
using backend.DTOs.Industry;
using backend.DTOs.Masters.Sectors;
using backend.Modules.Registration.Contracts;
using backend.Modules.Registration.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace backend.Controllers;

/// <summary>
/// Provides public submission and credential-protected tracking for
/// pre-approval industry registration applications.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/registrations")]
public class IndustryRegistrationController : ControllerBase
{
    private readonly IIndustryRegistrationService
        _registrationService;
    private readonly IRegistrationApplicationResubmissionService
        _resubmissionService;
    private readonly IRegistrationApplicationActivationService _activationService;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="IndustryRegistrationController"/> class.
    /// </summary>
    /// <param name="registrationService">
    /// Service responsible for processing temporary
    /// industry registrations.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the registration service is null.
    /// </exception>
    public IndustryRegistrationController(
        IIndustryRegistrationService registrationService,
        IRegistrationApplicationResubmissionService resubmissionService,
        IRegistrationApplicationActivationService activationService)
    {
        _registrationService = registrationService
            ?? throw new ArgumentNullException(
                nameof(registrationService));
        _resubmissionService = resubmissionService
            ?? throw new ArgumentNullException(nameof(resubmissionService));
        _activationService = activationService
            ?? throw new ArgumentNullException(nameof(activationService));
    }

    /// <summary>
    /// Submits a new registration application. This endpoint does not create
    /// an operational industry, plant, or contact person.
    /// </summary>
    /// <param name="request">
    /// Company, primary plant, and primary contact information required for
    /// the application.
    /// </param>
    /// <returns>
    /// An HTTP 201 response when registration succeeds.
    ///
    /// Validation, conflict, and database errors are handled
    /// by the application's global exception middleware.
    /// </returns>
    /// <response code="201">
    /// The registration application was submitted successfully.
    /// </response>
    /// <response code="400">
    /// The registration request contains missing or invalid data.
    /// </response>
    /// <response code="409">
    /// An industry with the supplied GSTIN, CIN, or company email
    /// already exists, or the plant code is already in use.
    /// </response>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("RegistrationSubmission")]
    [ProducesResponseType(
        typeof(IndustryRegistrationResponseDto),
        StatusCodes.Status201Created)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IndustryRegistrationResponseDto>>
        RegisterAsync(
            [FromBody] RegisterIndustryRequestDTO request)
    {
        var response = await _registrationService.RegisterAsync(request);

        return StatusCode(
            StatusCodes.Status201Created,
            response);
    }

    /// <summary>
    /// Lists the sectors currently accepted by public registration.
    /// </summary>
    [HttpGet("sectors")]
    [AllowAnonymous]
    [EnableRateLimiting("RegistrationTracking")]
    [ProducesResponseType(
        typeof(IReadOnlyList<SectorDto>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SectorDto>>>
        GetAvailableSectorsAsync(
            CancellationToken cancellationToken) =>
        Ok(await _registrationService.GetAvailableSectorsAsync(cancellationToken));

    /// <summary>
    /// Retrieves credential-scoped status, information requests, and
    /// applicant-visible history. Both tracking values are accepted only in
    /// the request body and are not logged.
    /// </summary>
    /// <param name="request">Application reference and tracking secret.</param>
    /// <returns>The applicant-safe tracking view.</returns>
    [HttpPost("tracking")]
    [AllowAnonymous]
    [EnableRateLimiting("RegistrationTracking")]
    [ProducesResponseType(
        typeof(RegistrationTrackingResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<RegistrationTrackingResponseDto>> TrackAsync(
        [FromBody] RegistrationTrackingRequestDto request)
    {
        var response = await _registrationService.TrackAsync(request);
        return Ok(response);
    }

    /// <summary>
    /// Responds to outstanding information requests and returns the
    /// application to Government Officer review. Credentials are accepted
    /// only in the request body.
    /// </summary>
    [HttpPost("resubmit")]
    [AllowAnonymous]
    [EnableRateLimiting("RegistrationTracking")]
    public async Task<ActionResult<RegistrationApplicationDetailDto>> ResubmitAsync(
        [FromBody] ResubmitRegistrationApplicationDto request,
        CancellationToken cancellationToken) =>
        Ok(await _resubmissionService.ResubmitAsync(request, cancellationToken));

    /// <summary>
    /// Establishes the approved applicant's first organization-administrator
    /// password. The tracking secret is never accepted in a URL or logged.
    /// </summary>
    [HttpPost("activate")]
    [AllowAnonymous]
    [EnableRateLimiting("RegistrationTracking")]
    [ProducesResponseType(typeof(OperationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<OperationResultDto>> ActivateAsync(
        [FromBody] ActivateRegistrationApplicationDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _activationService.ActivateAsync(request, cancellationToken));
    }
}
