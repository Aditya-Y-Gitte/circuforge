using backend.DTOs.Industry;
using backend.Services.Industries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

/// <summary>
/// Provides the temporary industry-registration endpoint.
///
/// This controller accepts company, primary plant, and primary
/// contact information and delegates registration processing to
/// <see cref="IIndustryRegistrationService"/>.
///
/// The temporary workflow immediately creates an industry,
/// primary plant, and primary contact with the industry status
/// set to PendingApproval.
///
/// This controller should eventually be updated when the dedicated
/// registration-application and approval workflow is implemented.
/// </summary>
[ApiController]
[Route("api/registrations")]
public class IndustryRegistrationController : ControllerBase
{
    private readonly IIndustryRegistrationService
        _registrationService;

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
        IIndustryRegistrationService registrationService)
    {
        _registrationService = registrationService
            ?? throw new ArgumentNullException(
                nameof(registrationService));
    }

    /// <summary>
    /// Registers a new industry together with its primary
    /// plant and primary contact person.
    /// </summary>
    /// <param name="request">
    /// Company, primary plant, and primary contact information
    /// required to complete the temporary registration.
    /// </param>
    /// <returns>
    /// An HTTP 201 response when registration succeeds.
    ///
    /// Validation, conflict, and database errors are handled
    /// by the application's global exception middleware.
    /// </returns>
    /// <response code="201">
    /// The industry registration was submitted successfully.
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
        await _registrationService.RegisterAsync(request);

        var response =
            new IndustryRegistrationResponseDto
            {
                Success = true,
                Status = "PendingApproval",
                Message =
                    "Industry registration submitted successfully."
            };

        return StatusCode(
            StatusCodes.Status201Created,
            response);
    }
}

/// <summary>
/// Represents the response returned after successfully
/// submitting a temporary industry registration.
/// </summary>
public class IndustryRegistrationResponseDto
{
    /// <summary>
    /// Gets or sets a value indicating whether the registration
    /// operation completed successfully.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the current registration status.
    /// </summary>
    public string Status { get; set; }
        = string.Empty;

    /// <summary>
    /// Gets or sets a human-readable result message.
    /// </summary>
    public string Message { get; set; }
        = string.Empty;
}