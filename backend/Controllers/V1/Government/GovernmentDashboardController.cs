

using backend.DTOs.Government.Dashboard;
using backend.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using backend.Services.Government;
using backend.Controllers.Government;

/// <summary>
/// Provides government dashboard analytics and KPI data.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentAccess)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/government/dashboard")]
public class GovernmentDashboardController : ControllerBase
{
    private readonly IGovernmentDashboardService _service;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="GovernmentDashboardController"/>.
    /// </summary>
    /// <param name="service">
    /// Dashboard service dependency.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when service is null.
    /// </exception>
    public GovernmentDashboardController(
        IGovernmentDashboardService service)
    {
        _service = service
            ?? throw new ArgumentNullException(nameof(service));
    }

    /// <summary>
    /// Retrieves dashboard metrics, analytics,
    /// material flows, alerts, and recent activities.
    /// </summary>
    /// <returns>
    /// Government dashboard data.
    /// </returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetDashboard()
    {
        var result =
            await _service.GetDashboardAsync();

        return Ok(result);
    }
}
