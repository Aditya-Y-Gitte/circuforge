
using backend.DTOs.Government.Reports;
using backend.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using backend.Services.Government;
using backend.Controllers.Government;

/// <summary>
/// Provides government reporting APIs.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/government/reports")]
public class GovernmentReportsController : ControllerBase
{
    private readonly IReportsService _service;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="GovernmentReportsController"/>.
    /// </summary>
    /// <param name="service">
    /// Reports service dependency.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when service is null.
    /// </exception>
    public GovernmentReportsController(
        IReportsService service)
    {
        _service = service
            ?? throw new ArgumentNullException(nameof(service));
    }

    /// <summary>
    /// Retrieves report dashboard data,
    /// available reports, and recent reports.
    /// </summary>
    /// <returns>
    /// Reports dashboard information.
    /// </returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get()
    {
        var result =
            await _service.GetReportsAsync();

        return Ok(result);
    }

    /// <summary>
    /// Generates a standard government report.
    /// </summary>
    /// <param name="request">
    /// Report generation parameters.
    /// </param>
    /// <returns>
    /// Downloadable report file.
    /// </returns>
    [HttpPost("generate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Generate(
        [FromBody] GenerateReportRequestDto request)
    {
        if (request is null)
        {
            return BadRequest(
                "Request body cannot be null.");
        }

        if (string.IsNullOrWhiteSpace(
                request.ReportType))
        {
            return BadRequest(
                "Report type is required.");
        }

        var file =
            await _service.GenerateReportAsync(request);

        if (file.Length == 0)
        {
            return BadRequest(
                "Report generation failed.");
        }

        var fileName =
            $"GovernmentReport_{DateTime.UtcNow:yyyyMMddHHmmss}.csv";

        return File(
            file,
            "text/csv",
            fileName);
    }

    /// <summary>
    /// Generates a custom government report.
    /// </summary>
    /// <param name="request">
    /// Custom report parameters.
    /// </param>
    /// <returns>
    /// Downloadable custom report file.
    /// </returns>
    [HttpPost("generate-custom")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GenerateCustom(
        [FromBody] CustomReportRequestDto request)
    {
        if (request is null)
        {
            return BadRequest(
                "Request body cannot be null.");
        }

        if (string.IsNullOrWhiteSpace(
                request.ReportName))
        {
            return BadRequest(
                "Report name is required.");
        }

        var file =
            await _service.GenerateCustomReportAsync(
                request);

        if (file.Length == 0)
        {
            return BadRequest(
                "Custom report generation failed.");
        }

        var fileName =
            $"CustomReport_{DateTime.UtcNow:yyyyMMddHHmmss}.csv";

        return File(
            file,
            "text/csv",
            fileName);
    }
}
