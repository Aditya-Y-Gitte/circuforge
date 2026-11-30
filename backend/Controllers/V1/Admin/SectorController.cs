using backend.DTOs.Admin.Sector;
using backend.Services.Admin;
using backend.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers.V1.Admin;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentSuperAdmin)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/sectors")]
public class SectorController : ControllerBase
{
    private readonly ISectorService _service;

    public SectorController(
        ISectorService service)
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
            CreateSectorRequest request)
    {
        return Ok(
            await _service.CreateAsync(
                request));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult>
        Update(
            Guid id,
            UpdateSectorRequest request)
    {
        await _service.UpdateAsync(
            id,
            request);

        return Ok(
            "Sector updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult>
        Delete(Guid id)
    {
        await _service.DeleteAsync(id);

        return Ok(
            "Sector deleted successfully");
    }
}
