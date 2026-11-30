using backend.DTOs.Admin.Unit;
using backend.Services.Admin;
using backend.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers.V1.Admin;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentSuperAdmin)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/units")]
public class UnitController : ControllerBase
{
    private readonly IUnitService _service;

    public UnitController(
        IUnitService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult>
        GetAll()
    {
        return Ok(
            await _service.GetAllAsync());
    }

    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateUnitRequest request)
    {
        return Ok(
            await _service.CreateAsync(
                request));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult>
        Update(
            Guid id,
            UpdateUnitRequest request)
    {
        await _service.UpdateAsync(
            id,
            request);

        return Ok(
            "Unit updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult>
        Delete(Guid id)
    {
        await _service.DeleteAsync(id);

        return Ok(
            "Unit deleted successfully");
    }
}
